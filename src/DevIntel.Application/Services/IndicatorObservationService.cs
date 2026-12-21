using System.Globalization;
using DevIntel.Application.Absractions;
using DevIntel.Application.Enums;
using DevIntel.Application.Exception;
using DevIntel.Application.Models;

namespace DevIntel.Application.Services;

public class IndicatorObservationService (IDevelopmentDataProvider provider)
    : IIndicatorObservationService
{
    private const int MaxCountries = 20;
    private const int MaxObservations = 500;

    public async Task<IndicatorObservationResult> GetObservationsAsync(
        IndicatorObservationRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateRequest(request);

        var countryCodes = await ResolveCountryCodesAsync(
            request.CountryCodes,
            cancellationToken);

        ValidateObservationLimit(
            countryCodes.Length,
            request.StartYear,
            request.EndYear);

        var indicator = await ResolveIndicatorAsync(
            request.IndicatorCode,
            cancellationToken);

        var series = await provider.GetObservationsAsync(
            countryCodes,
            indicator.Code,
            request.StartYear,
            request.EndYear,
            cancellationToken);

        var lookup = BuildObservationLookup(
            series.Observations,
            countryCodes,
            indicator.Code,
            request.StartYear,
            request.EndYear);

        return BuildResult(
            request,
            countryCodes,
            indicator,
            series,
            lookup,
            cancellationToken);
    }

    private static void ValidateRequest(
        IndicatorObservationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.CountryCodes);

        ArgumentException.ThrowIfNullOrWhiteSpace(
            request.IndicatorCode);

        if (request.CountryCodes.Count is 0 or > MaxCountries)
        {
            throw new ArgumentException(
                $"Provide between 1 and {MaxCountries} countries.");
        }

        if (request.CountryCodes.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException(
                "Country codes cannot be empty.");
        }

        if (request.StartYear < 1900 ||
            request.EndYear > 2100 ||
            request.StartYear > request.EndYear)
        {
            throw new ArgumentException(
                "Invalid observation year range.");
        }
    }

    private static void ValidateObservationLimit(
        int countryCount,
        int startYear,
        int endYear)
    {
        var expected = countryCount * (endYear - startYear + 1);

        if (expected > MaxObservations)
        {
            throw new ArgumentException(
                $"A maximum of {MaxObservations} observations " +
                "can be requested.");
        }
    }

    private async Task<string[]> ResolveCountryCodesAsync(
        IReadOnlyCollection<string> requestedCodes,
        CancellationToken cancellationToken)
    {
        var countries = await provider.GetCountriesAsync(
            cancellationToken);

        var resolvedCodes = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var requestedCode in requestedCodes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var normalizedCode = requestedCode
                .Trim()
                .ToUpperInvariant();

            var country = countries.FirstOrDefault(country =>
                string.Equals(
                    country.Code,
                    normalizedCode,
                    StringComparison.OrdinalIgnoreCase) ||
                string.Equals(
                    country.Iso2Code,
                    normalizedCode,
                    StringComparison.OrdinalIgnoreCase));

            if (country is null)
            {
                throw new ResourceNotFoundException(
                    "Country",
                    normalizedCode);
            }

            resolvedCodes.Add(
                country.Code.ToUpperInvariant());
        }

        return resolvedCodes
            .OrderBy(code => code, StringComparer.Ordinal)
            .ToArray();
    }

    private async Task<EconomicIndicator> ResolveIndicatorAsync(
        string indicatorCode,
        CancellationToken cancellationToken)
    {
        var normalizedCode = indicatorCode
            .Trim()
            .ToUpperInvariant();

        var indicator = await provider.GetIndicatorAsync(
            normalizedCode,
            cancellationToken);

        return indicator ??
            throw new ResourceNotFoundException(
                "Indicator",
                normalizedCode);
    }

    private static Dictionary<
        (string CountryCode, string Period),
        IndicatorObservation> BuildObservationLookup(
            IReadOnlyList<IndicatorObservation> observations,
            IReadOnlyCollection<string> countryCodes,
            string indicatorCode,
            int startYear,
            int endYear)
    {
        var lookup = new Dictionary<
            (string CountryCode, string Period),
            IndicatorObservation>();

        var requestedCountries = new HashSet<string>(
            countryCodes,
            StringComparer.OrdinalIgnoreCase);

        foreach (var observation in observations)
        {
            var countryCode = observation.CountryCode
                .ToUpperInvariant();

            if (!requestedCountries.Contains(countryCode))
            {
                throw new DataIntegrityException(
                    $"Unexpected country: {countryCode}.");
            }

            if (!string.Equals(
                observation.IndicatorCode,
                indicatorCode,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new DataIntegrityException(
                    "Provider returned an unexpected indicator.");
            }

            if (!int.TryParse(
                    observation.Period,
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out var year) ||
                year < startYear ||
                year > endYear)
            {
                throw new DataIntegrityException(
                    $"Unexpected observation period: " +
                    $"{observation.Period}.");
            }

            var key = (
                countryCode,
                year.ToString(CultureInfo.InvariantCulture));

            if (!lookup.TryAdd(key, observation))
            {
                throw new DataIntegrityException(
                    $"Duplicate observation detected for " +
                    $"{countryCode}, {observation.Period}.");
            }
        }

        return lookup;
    }

    private static IndicatorObservationResult BuildResult(
        IndicatorObservationRequest request,
        IReadOnlyCollection<string> countryCodes,
        EconomicIndicator indicator,
        IndicatorSeries series,
        Dictionary<
            (string CountryCode, string Period),
            IndicatorObservation> lookup,
        CancellationToken cancellationToken)
    {
        var available = new List<IndicatorObservation>();
        var missing = new List<MissingObservation>();

        foreach (var countryCode in countryCodes)
        {
            for (var year = request.StartYear;
                 year <= request.EndYear;
                 year++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var period = year.ToString(
                    CultureInfo.InvariantCulture);

                if (!lookup.TryGetValue(
                    (countryCode, period),
                    out var observation))
                {
                    missing.Add(new MissingObservation(
                        countryCode,
                        period,
                        MissingObservationReason
                            .NotReturnedByProvider));

                    continue;
                }

                if (observation.Value is null)
                {
                    missing.Add(new MissingObservation(
                        countryCode,
                        period,
                        MissingObservationReason.NullValue));

                    continue;
                }

                available.Add(observation);
            }
        }

        var expected = countryCodes.Count *
            (request.EndYear - request.StartYear + 1);

        var status = DetermineAvailability(
            available.Count,
            expected);

        var completeness = Math.Round(
            (decimal)available.Count / expected * 100,
            2);

        return new IndicatorObservationResult(
            Status: status,
            IndicatorCode: indicator.Code,
            IndicatorName: indicator.Name,
            Provider: series.Provider,
            SourceId: series.SourceId,
            LastUpdated: series.LastUpdated,
            RetrievedAt: series.RetrievedAt,
            ExpectedObservations: expected,
            AvailableObservations: available.Count,
            MissingObservations: missing.Count,
            CompletenessPercentage: completeness,
            Observations: available.ToArray(),
            Missing: missing.ToArray(),
            Message: BuildMessage(
                status,
                available.Count,
                expected));
    }

    private static ObservationAvailability DetermineAvailability(
        int available,
        int expected)
    {
        if (available == 0)
            return ObservationAvailability.NoData;

        return available == expected
            ? ObservationAvailability.Complete
            : ObservationAvailability.Partial;
    }

    private static string BuildMessage(
        ObservationAvailability status,
        int available,
        int expected)
    {
        return status switch
        {
            ObservationAvailability.Complete =>
                "All requested observations are available.",

            ObservationAvailability.Partial =>
                $"{available} of {expected} requested " +
                "observations are available.",

            ObservationAvailability.NoData =>
                "No observations are available for the " +
                "requested indicator, countries and period.",

            _ => throw new ArgumentOutOfRangeException(
                nameof(status))
        };
    }
}
