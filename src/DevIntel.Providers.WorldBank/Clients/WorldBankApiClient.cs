namespace DevIntel.Providers.WorldBank.Clients;

using DevIntel.Application.Absractions;
using DevIntel.Application.Models;
using DevIntel.Providers.WorldBank.Configurations;
using DevIntel.Providers.WorldBank.Contracts;
using DevIntel.Providers.WorldBank.Exception;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

public sealed class WorldBankApiClient
    : IDevelopmentDataProvider
{
    private readonly HttpClient _httpClient;
    private readonly WorldBankOptions _options;
    private readonly ILogger<WorldBankApiClient> _logger;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web)
        {
            NumberHandling =
                JsonNumberHandling.AllowReadingFromString
        };

    public WorldBankApiClient(
        HttpClient httpClient,
        IOptions<WorldBankOptions> options,
        ILogger<WorldBankApiClient> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<IReadOnlyList<Country>> GetCountriesAsync(
        CancellationToken cancellationToken = default)
    {
        var result = await GetAllPagesAsync<WorldBankCountry>(
            "country?format=json",
            cancellationToken);

        return result.Data
            .Where(country => country.Region?.Id != "NA")
            .Select(MapCountry)
            .ToArray();
    }

    public async Task<Country?> GetCountryAsync(
        string countryCode,
        CancellationToken cancellationToken = default)
    {
        var code = ValidateCountryCode(countryCode);

        var result = await GetAllPagesAsync<WorldBankCountry>(
            $"country/{code}?format=json",
            cancellationToken);

        return result.Data
            .Select(MapCountry)
            .FirstOrDefault();
    }

    public async Task<IReadOnlyList<EconomicIndicator>>
        GetIndicatorsAsync(
            CancellationToken cancellationToken = default)
    {
        var result =
            await GetAllPagesAsync<WorldBankIndicator>(
                $"indicator?format=json&source={_options.SourceId}",
                cancellationToken);

        return result.Data
            .Select(MapIndicator)
            .ToArray();
    }

    public async Task<EconomicIndicator?> GetIndicatorAsync(
        string indicatorCode,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(indicatorCode);

        var normalizedCode = indicatorCode
            .Trim()
            .ToUpperInvariant();

        var indicators = await GetIndicatorsAsync(
            cancellationToken);

        return indicators.FirstOrDefault(indicator =>
            string.Equals(
                indicator.Code,
                normalizedCode,
                StringComparison.OrdinalIgnoreCase));
    }

    public async Task<IndicatorSeries> GetObservationsAsync(
        IReadOnlyCollection<string> countryCodes,
        string indicatorCode,
        int startYear,
        int endYear,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(countryCodes);

        if (countryCodes.Count is 0 or > 50)
        {
            throw new ArgumentException(
                "Provide between 1 and 50 country codes.",
                nameof(countryCodes));
        }

        if (startYear < 1900 ||
            endYear > 2100 ||
            startYear > endYear)
        {
            throw new ArgumentOutOfRangeException(
                nameof(startYear),
                "Invalid year range.");
        }

        var countries = string.Join(
            ";",
            countryCodes
                .Select(ValidateCountryCode)
                .Distinct(StringComparer.OrdinalIgnoreCase));

        var indicator = ValidateIndicatorCode(indicatorCode);

        var endpoint =
            $"country/{countries}/indicator/{indicator}" +
            $"?format=json" +
            $"&date={startYear}:{endYear}" +
            $"&source={_options.SourceId}";

        var result =
            await GetAllPagesAsync<WorldBankObservation>(
                endpoint,
                cancellationToken);

        DateOnly? lastUpdated = DateOnly.TryParseExact(
            result.Metadata.LastUpdated,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var parsedDate)
                ? parsedDate
                : null;

        var observations = result.Data
            .Select(MapObservation)
            .OrderBy(x => x.CountryCode)
            .ThenBy(x => x.Period)
            .ToArray();

        return new IndicatorSeries(
            Provider: "World Bank",
            SourceId: result.Metadata.SourceId ??
                      _options.SourceId.ToString(
                          CultureInfo.InvariantCulture),
            LastUpdated: lastUpdated,
            RetrievedAt: DateTimeOffset.UtcNow,
            Observations: observations);
    }

    private async Task<WorldBankPage<T>> GetAllPagesAsync<T>(
        string endpoint,
        CancellationToken cancellationToken)
    {
        var firstPage = await GetPageAsync<T>(
            endpoint,
            1,
            cancellationToken);

        var totalPages = firstPage.Metadata.Pages;

        if (totalPages > _options.MaxPages)
        {
            throw new WorldBankApiException(
                $"Requested dataset contains {totalPages} pages. " +
                $"Configured maximum: {_options.MaxPages}.");
        }

        var results = new List<T>(firstPage.Data);

        for (var page = 2; page <= totalPages; page++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var nextPage = await GetPageAsync<T>(
                endpoint,
                page,
                cancellationToken);

            if (nextPage.Metadata.Pages != totalPages ||
                nextPage.Metadata.Total != firstPage.Metadata.Total)
            {
                throw new WorldBankApiException(
                    "Dataset pagination changed during retrieval.");
            }

            results.AddRange(nextPage.Data);
        }

        if (results.Count != firstPage.Metadata.Total)
        {
            throw new WorldBankApiException(
                "Retrieved record count does not match API metadata.");
        }

        return new WorldBankPage<T>(
            firstPage.Metadata,
            results);
    }

    private async Task<WorldBankPage<T>> GetPageAsync<T>(
        string endpoint,
        int pageNumber,
        CancellationToken cancellationToken)
    {
        var requestUri =
            $"{endpoint}&page={pageNumber}" +
            $"&per_page={_options.PageSize}";

        _logger.LogDebug(
            "Requesting World Bank API page {Page}: {Endpoint}",
            pageNumber,
            endpoint);

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            requestUri);

        using var response = await _httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseContentRead,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new WorldBankApiException(
                $"World Bank API returned HTTP " +
                $"{(int)response.StatusCode}.");
        }

        await using var stream =
            await response.Content.ReadAsStreamAsync(
                cancellationToken);

        try
        {
            using var document = await JsonDocument.ParseAsync(
                stream,
                cancellationToken: cancellationToken);

            var root = document.RootElement;

            ThrowIfApiError(root);

            if (root.ValueKind != JsonValueKind.Array ||
                root.GetArrayLength() != 2)
            {
                throw new WorldBankApiException(
                    "Unexpected World Bank response structure.");
            }

            var metadata = root[0]
                .Deserialize<WorldBankMetadata>(JsonOptions)
                ?? throw new WorldBankApiException(
                    "Missing pagination metadata.");

            if (metadata.Pages < 0 ||
                metadata.Total < 0 ||
                (metadata.Total > 0 && metadata.Pages == 0) ||
                (metadata.Pages > 0 && metadata.Page != pageNumber))
            {
                throw new WorldBankApiException(
                    "Invalid World Bank pagination metadata.");
            }

            List<T> data = root[1].ValueKind switch
            {
                JsonValueKind.Null => [],

                JsonValueKind.Array =>
                    root[1].Deserialize<List<T>>(JsonOptions)
                    ?? [],

                _ => throw new WorldBankApiException(
                    "Unexpected data collection format.")
            };

            return new WorldBankPage<T>(
                metadata,
                data);
        }
        catch (JsonException exception)
        {
            throw new WorldBankApiException(
                "Unable to parse the World Bank API response.",
                exception);
        }
    }


    private static void ThrowIfApiError(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Array ||
            root.GetArrayLength() == 0)
        {
            return;
        }

        var firstElement = root[0];

        if (firstElement.ValueKind != JsonValueKind.Object ||
            !firstElement.TryGetProperty(
                "message", out var messages))
        {
            return;
        }

        if (messages.ValueKind != JsonValueKind.Array ||
            messages.GetArrayLength() == 0)
        {
            throw new WorldBankApiException(
                "UNKNOWN",
                "Unknown error",
                "The World Bank returned an invalid error response.");
        }

        var error = messages[0];

        if (error.ValueKind != JsonValueKind.Object)
        {
            throw new WorldBankApiException(
                "UNKNOWN",
                "Unknown error",
                "The World Bank returned an invalid error response.");
        }

        var errorCode = error.TryGetProperty("id", out var id)
            ? id.ToString()
            : "UNKNOWN";

        var errorKey = error.TryGetProperty("key", out var key)
            ? key.ToString()
            : "Unknown error";

        var errorMessage = error.TryGetProperty("value", out var value)
            ? value.ToString()
            : "An unknown World Bank API error occurred.";

        throw new WorldBankApiException(
            errorCode,
            errorKey,
            errorMessage);
    }


    private static string ValidateCountryCode(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        var normalized = value.Trim().ToUpperInvariant();

        if (!Regex.IsMatch(normalized, @"\A[A-Z]{2,3}\z"))
        {
            throw new ArgumentException(
                "Invalid country or aggregate code.",
                nameof(value));
        }

        return normalized;
    }

    private static string ValidateIndicatorCode(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        var normalized = value.Trim().ToUpperInvariant();

        if (!Regex.IsMatch(
            normalized,
            @"\A[A-Z0-9][A-Z0-9._-]{0,99}\z"))
        {
            throw new ArgumentException(
                "Invalid indicator code.",
                nameof(value));
        }

        return normalized;
    }

    private static Country MapCountry(WorldBankCountry country)
        => new(
            country.Id,
            country.Iso2Code,
            country.Name,
            country.Region?.Value ?? string.Empty,
            country.IncomeLevel?.Value ?? string.Empty,
            country.CapitalCity);

    private static EconomicIndicator MapIndicator(
        WorldBankIndicator indicator)
        => new(
            indicator.Id,
            indicator.Name,
            indicator.Unit,
            indicator.SourceNote,
            indicator.Source?.Id ?? string.Empty,
            indicator.Source?.Value ?? string.Empty,
            indicator.SourceOrganization);

    private static IndicatorObservation MapObservation(
        WorldBankObservation observation)
        => new(
            observation.CountryIso3Code,
            observation.Country?.Value ?? string.Empty,
            observation.Indicator?.Id ?? string.Empty,
            observation.Indicator?.Value ?? string.Empty,
            observation.Date,
            observation.Value,
            observation.Unit,
            observation.ObservationStatus);
}
