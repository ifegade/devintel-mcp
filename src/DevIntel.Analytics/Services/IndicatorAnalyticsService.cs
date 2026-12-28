using System.Globalization;
using DevIntel.Analytics.Abstractions;
using DevIntel.Analytics.Calculators;
using DevIntel.Analytics.Models;
using DevIntel.Analytics.Policies;
using DevIntel.Application.Absractions;
using DevIntel.Application.Models;

namespace DevIntel.Analytics.Services;

public sealed class IndicatorAnalyticsService(
    IIndicatorObservationService observationService) : IIndicatorAnalyticsService
{
    private const string MethodologyVersion = "growth-V1";

    public async Task<GrowthAnalysisResult> CalculateGrowthAsync(GrowthAnalysisRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateRequest(request);

        cancellationToken.ThrowIfCancellationRequested();

        var indicatorCode = request.IndicatorCode.Trim().ToUpperInvariant();

        ValidateIndicator(indicatorCode);

        var observationRequest = new IndicatorObservationRequest(
            CountryCodes: request.CountryCodes,
            IndicatorCode: indicatorCode,
            StartYear: request.StartYear,
            EndYear: request.EndYear);

        var observations = await observationService.GetObservationsAsync(
            observationRequest, cancellationToken);

        var countryCodes = observations.Observations
            .Select(observation => observation.CountryCode)
            .Concat(observations.Missing.Select(x => x.CountryCode))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToArray();

        var observationsByCountry =
            observations.Observations.ToLookup(
                x => x.CountryCode,
                StringComparer.OrdinalIgnoreCase);

        var countryResults = new List<CountryGrowthResult>();

        foreach (var countryCode in countryCodes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            
            var countryResult = AnalyzeCountry(countryCode, observationsByCountry[countryCode], request.StartYear, request.EndYear);
            
            countryResults.Add(countryResult);
        }

        return new GrowthAnalysisResult(
            IndicatorCode: observations.IndicatorCode,
            IndicatorName: observations.IndicatorName,
            Provider: observations.Provider,
            SourceId: observations.SourceId,
            LastUpdated: observations.LastUpdated,
            RetrievedAt: observations.RetrievedAt,
            StartYear: request.StartYear,
            EndYear: request.EndYear,
            MethodologyVersion: MethodologyVersion,
            Countries: countryResults.AsReadOnly(),
            Limitations: IndicatorAnalysisPolicy.GetLimitations(indicatorCode));
    }

    private CountryGrowthResult AnalyzeCountry(string countryCode, 
        IEnumerable<IndicatorObservation> observations, 
        int startYear, 
        int endYear)
    {
        var observationsByYear = observations
            .ToDictionary(
                observation => int.Parse(observation.Period, CultureInfo.InvariantCulture),
                observation => observation.Value);
        
        decimal? GetValue(int year)
        {
            return observationsByYear.TryGetValue(
                year, out var value)
                ? value
                : null;
        }
        
        var startValue = GetValue(startYear);
        var endValue = GetValue(endYear);

        var numberOfYears = endYear - startYear;

        var growth = GrowthCalculator.Calculate(
            startValue,
            endValue,
            numberOfYears);

        var expectedObservations = numberOfYears + 1;

        var availableObservations = Enumerable.Range(startYear,
                expectedObservations)
            .Count(year => GetValue(year).HasValue);
        
        var completenessPercentage = (decimal)availableObservations / expectedObservations * 100m;

        var yearOverYearGrowth = CalculateYearOverYearGrowth(observationsByYear, startYear, endYear);
        
        var warning = new List<string>();

        if (growth.Message is not null)
        {
            warning.Add(growth.Message);
        }

        if (availableObservations < expectedObservations)
        {
            var missing = expectedObservations - availableObservations;
            warning.Add($"{missing} annual observations are missing.");
        }

        if (yearOverYearGrowth.Any(x => x.Status == GrowthStatus.InvalidBaseline))
        {
            warning.Add(
                "Some annual growth rates are undefined " +
                "under the selected growth methodology.");
        }
        
        var status = growth.Status;

        if (status == GrowthStatus.Complete &&
            (availableObservations < expectedObservations ||
             yearOverYearGrowth.Any(
                 x => x.Status != GrowthStatus.Complete)))
        {
            status = GrowthStatus.Partial;
        }

        return new CountryGrowthResult(
            CountryCode: countryCode,
            StartYear: startYear,
            EndYear: endYear,
            StartValue: startValue,
            EndValue: endValue,
            AbsoluteChange: growth.AbsoluteChange,
            TotalGrowthPercentage: growth.PercentageGrowth,
            CompoundAnnualGrowthRate:
            growth.CompoundAnnualGrowthRate,
            ExpectedObservations: expectedObservations,
            AvailableObservations: availableObservations,
            CompletenessPercentage: completenessPercentage,
            Status: status,
            YearOverYearGrowth: yearOverYearGrowth,
            Warnings: warning.AsReadOnly());
    }
    private static IReadOnlyList<YearOverYearGrowth>
        CalculateYearOverYearGrowth(
            IReadOnlyDictionary<int, decimal?> observations,
            int startYear,
            int endYear)
    {
        var results = new List<YearOverYearGrowth>();

        for (var year = startYear + 1;
             year <= endYear;
             year++)
        {
            observations.TryGetValue(
                year - 1,
                out var previousValue);

            observations.TryGetValue(
                year,
                out var currentValue);

            var result =
                GrowthCalculator.CalculateYearOverYear(
                    previousYear: year - 1,
                    previousValue: previousValue,
                    currentYear: year,
                    currentValue: currentValue);

            results.Add(result);
        }

        return results.AsReadOnly();
    }

    private void ValidateIndicator(string indicatorCode)
    {
        if (!IndicatorAnalysisPolicy.SupportsGrowth(
                indicatorCode))
        {
            throw new ArgumentException(
                $"Growth analysis is not supported for " +
                $"indicator '{indicatorCode}'. " +
                "Use an indicator that supports " +
                "relative growth calculations.");
        }
    }

    private void ValidateRequest(GrowthAnalysisRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        ArgumentNullException.ThrowIfNull(
            request.CountryCodes);

        ArgumentException.ThrowIfNullOrWhiteSpace(
            request.IndicatorCode);

        if (request.CountryCodes.Count is < 1 or > 20)
        {
            throw new ArgumentException(
                "Between 1 and 20 countries are required.");
        }

        if (request.StartYear < 1900 ||
            request.EndYear > 2100 ||
            request.StartYear >= request.EndYear)
        {
            throw new ArgumentException(
                "The year range must be between 1900 and " +
                "2100 and span at least one year.");
        }
    }
}