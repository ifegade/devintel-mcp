using System.Diagnostics;
using DevIntel.Application.Absractions;
using DevIntel.Application.Models;
using DevIntel.Infrastructure.Configurations;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DevIntel.Infrastructure.Caching;

public sealed class CachedDevelopmentDataProvider(
    IDevelopmentDataProvider innerProvider,
    HybridCache cache,
    CachePolicy policy,
    IOptions<CachingOptions> options,
    ILogger<CachedDevelopmentDataProvider> logger)
    : IDevelopmentDataProvider
{
    private readonly CachingOptions settings = options.Value;

    private string Prefix => settings.KeyPrefix;

    public async Task<IReadOnlyList<Country>> GetCountriesAsync(
        CancellationToken cancellationToken = default)
    {
        if (!settings.Enabled)
        {
            LogCacheBypass(nameof(GetCountriesAsync));

            return await innerProvider.GetCountriesAsync(
                cancellationToken);
        }

        var key = CacheKeys.Countries(Prefix);

        var countries = await GetOrCreateAsync(
            key,
            async ct =>
            {
                var result = await innerProvider
                    .GetCountriesAsync(ct);

                return result.ToArray();
            },
            policy.Countries,
            [
                CacheTags.All(Prefix),
                CacheTags.Countries(Prefix)
            ],
            cancellationToken);

        return Array.AsReadOnly(countries);
    }

    public async Task<Country?> GetCountryAsync(
        string countryCode,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(countryCode);

        var normalizedCode = Normalize(countryCode);

        if (!settings.Enabled)
        {
            LogCacheBypass(nameof(GetCountryAsync));

            return await innerProvider.GetCountryAsync(
                normalizedCode,
                cancellationToken);
        }

        var key = CacheKeys.Country(
            Prefix,
            normalizedCode);

        return await GetResourceAsync(
            key,
            ct => innerProvider.GetCountryAsync(
                normalizedCode,
                ct),
            [
                CacheTags.All(Prefix),
                CacheTags.Countries(Prefix)
            ],
            cancellationToken);
    }

    public async Task<IReadOnlyList<EconomicIndicator>>
        GetIndicatorsAsync(
            CancellationToken cancellationToken = default)
    {
        if (!settings.Enabled)
        {
            LogCacheBypass(nameof(GetIndicatorsAsync));

            return await innerProvider.GetIndicatorsAsync(
                cancellationToken);
        }

        var key = CacheKeys.Indicators(Prefix);

        var indicators = await GetOrCreateAsync(
            key,
            async ct =>
            {
                var result = await innerProvider
                    .GetIndicatorsAsync(ct);

                return result.ToArray();
            },
            policy.Indicators,
            [
                CacheTags.All(Prefix),
                CacheTags.Indicators(Prefix)
            ],
            cancellationToken);

        return Array.AsReadOnly(indicators);
    }

    public async Task<EconomicIndicator?> GetIndicatorAsync(
        string indicatorCode,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(indicatorCode);

        var normalizedCode = Normalize(indicatorCode);

        if (!settings.Enabled)
        {
            LogCacheBypass(nameof(GetIndicatorAsync));

            return await innerProvider.GetIndicatorAsync(
                normalizedCode,
                cancellationToken);
        }

        var key = CacheKeys.Indicator(
            Prefix,
            normalizedCode);

        return await GetResourceAsync(
            key,
            async ct =>
            {
                // Reuse the cached indicator catalog.
                // Avoid downloading the complete catalog again.

                var indicators = await GetIndicatorsAsync(ct);

                return indicators.FirstOrDefault(indicator =>
                    string.Equals(
                        indicator.Code,
                        normalizedCode,
                        StringComparison.OrdinalIgnoreCase));
            },
            [
                CacheTags.All(Prefix),
                CacheTags.Indicators(Prefix)
            ],
            cancellationToken);
    }

    public async Task<IndicatorSeries> GetObservationsAsync(
        IReadOnlyCollection<string> countryCodes,
        string indicatorCode,
        int startYear,
        int endYear,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(countryCodes);

        ArgumentException.ThrowIfNullOrWhiteSpace(
            indicatorCode);

        if (countryCodes.Count == 0)
        {
            throw new ArgumentException(
                "At least one country code is required.",
                nameof(countryCodes));
        }

        if (startYear < 1900 ||
            endYear > 2100 ||
            startYear > endYear)
        {
            throw new ArgumentException(
                "Invalid observation year range.");
        }

        var normalizedCountries = countryCodes
            .Select(Normalize)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(code => code, StringComparer.Ordinal)
            .ToArray();

        var normalizedIndicator = Normalize(indicatorCode);

        if (!settings.Enabled)
        {
            LogCacheBypass(nameof(GetObservationsAsync));

            return await innerProvider.GetObservationsAsync(
                normalizedCountries,
                normalizedIndicator,
                startYear,
                endYear,
                cancellationToken);
        }

        var key = CacheKeys.Observations(
            Prefix,
            normalizedCountries,
            normalizedIndicator,
            startYear,
            endYear);

        logger.LogDebug(
            "Observation cache request. " +
            "Indicator: {IndicatorCode}, " +
            "Countries: {CountryCodes}, " +
            "StartYear: {StartYear}, " +
            "EndYear: {EndYear}",
            normalizedIndicator,
            string.Join(",", normalizedCountries),
            startYear,
            endYear);

        var series = await GetOrCreateAsync(
            key,
            ct => innerProvider.GetObservationsAsync(
                normalizedCountries,
                normalizedIndicator,
                startYear,
                endYear,
                ct),
            policy.Observations,
            [
                CacheTags.All(Prefix),
                CacheTags.Observations(Prefix)
            ],
            cancellationToken);

        // Protect the cached observation collection from
        // accidental mutation by consumers.

        return series with
        {
            Observations = Array.AsReadOnly(
                series.Observations.ToArray())
        };
    }

    private async Task<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        HybridCacheEntryOptions entryOptions,
        string[] tags,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var stopwatch = Stopwatch.StartNew();
        var factoryExecuted = 0;
        var outcome = "UNKNOWN";

        logger.LogInformation(
            "Cache lookup started. Key: {CacheKey}",
            key);

        try
        {
            var result = await cache.GetOrCreateAsync<T>(
                key,
                async ct =>
                {
                    Interlocked.Exchange(
                        ref factoryExecuted,
                        1);

                    logger.LogInformation(
                        "Cache MISS. Executing factory. " +
                        "Key: {CacheKey}",
                        key);

                    var factoryStopwatch =
                        Stopwatch.StartNew();

                    try
                    {
                        var value = await factory(ct);

                        logger.LogInformation(
                            "Cache factory completed. " +
                            "Key: {CacheKey}, " +
                            "Duration: {ElapsedMilliseconds}ms",
                            key,
                            factoryStopwatch.Elapsed
                                .TotalMilliseconds);

                        return value;
                    }
                    finally
                    {
                        factoryStopwatch.Stop();
                    }
                },
                options: entryOptions,
                tags: tags,
                cancellationToken: cancellationToken);

            outcome =
                Volatile.Read(ref factoryExecuted) == 1
                    ? "MISS"
                    : "HIT_OR_COALESCED";

            return result;
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            outcome = "CANCELLED";

            logger.LogDebug(
                "Cache lookup cancelled. Key: {CacheKey}",
                key);

            throw;
        }
        catch (Exception exception)
        {
            outcome = "FAILED";

            logger.LogError(
                exception,
                "Cache lookup failed. Key: {CacheKey}",
                key);

            throw;
        }
        finally
        {
            stopwatch.Stop();

            logger.LogInformation(
                "Cache lookup completed. " +
                "Key: {CacheKey}, " +
                "Outcome: {CacheOutcome}, " +
                "Duration: {ElapsedMilliseconds}ms",
                key,
                outcome,
                stopwatch.Elapsed.TotalMilliseconds);
        }
    }

    private async Task<T?> GetResourceAsync<T>(
        string key,
        Func<CancellationToken, Task<T?>> factory,
        string[] tags,
        CancellationToken cancellationToken)
        where T : class
    {
        var entry = await GetOrCreateAsync(
            key,
            async ct =>
            {
                var value = await factory(ct);

                if (value is null)
                {
                    logger.LogInformation(
                        "Resource not found. " +
                        "Caching negative result. " +
                        "Key: {CacheKey}",
                        key);
                }

                return CacheEntry<T>.From(value);
            },
            policy.Negative,
            tags,
            cancellationToken);

        if (!entry.Found)
        {
            logger.LogDebug(
                "Resource unavailable. Key: {CacheKey}",
                key);
        }

        return entry.Value;
    }

    private void LogCacheBypass(string operation)
    {
        logger.LogInformation(
            "Cache bypassed because caching is disabled. " +
            "Operation: {Operation}",
            operation);
    }

    private static string Normalize(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        return value.Trim().ToUpperInvariant();
    }
}