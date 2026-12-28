using System.Diagnostics;
using DevIntel.Application.Absractions;
using DevIntel.Application.Models;
using DevIntel.Infrastructure.Configurations;
using DevIntel.Infrastructure.Observability;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DevIntel.Infrastructure.Caching;

public sealed class CachedDevelopmentDataProvider(
    IDevelopmentDataProvider innerProvider,
    HybridCache cache,
    CachePolicy policy,
    IOptions<CachingOptions> options,
    ILogger<CachedDevelopmentDataProvider> logger,
    CacheTelemetry telemetry)
    : IDevelopmentDataProvider
{
    private readonly CachingOptions settings = options.Value;

    private string Prefix => settings.KeyPrefix;

    public async Task<IReadOnlyList<Country>> GetCountriesAsync(
        CancellationToken cancellationToken = default)
    {
        if (!settings.Enabled)
        {
            RecordCacheBypass(CacheCategory.Countries);

            return await innerProvider.GetCountriesAsync(
                cancellationToken);
        }

        var countries = await GetOrCreateAsync(
            category: CacheCategory.Countries,
            key: CacheKeys.Countries(Prefix),
            factory: async ct =>
            {
                var result = await innerProvider
                    .GetCountriesAsync(ct);

                return result.ToArray();
            },
            entryOptions: policy.Countries,
            tags:
            [
                CacheTags.All(Prefix),
                CacheTags.Countries(Prefix)
            ],
            cancellationToken: cancellationToken);

        return Array.AsReadOnly(countries);
    }

    public async Task<Country?> GetCountryAsync(
        string countryCode,
        CancellationToken cancellationToken = default)
    {
        var normalizedCode = Normalize(countryCode);

        if (!settings.Enabled)
        {
            RecordCacheBypass(CacheCategory.Country);

            return await innerProvider.GetCountryAsync(
                normalizedCode,
                cancellationToken);
        }

        return await GetResourceAsync(
            category: CacheCategory.Country,
            key: CacheKeys.Country(
                Prefix,
                normalizedCode),
            factory: ct => innerProvider.GetCountryAsync(
                normalizedCode,
                ct),
            tags:
            [
                CacheTags.All(Prefix),
                CacheTags.Countries(Prefix)
            ],
            cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<EconomicIndicator>>
        GetIndicatorsAsync(
            CancellationToken cancellationToken = default)
    {
        if (!settings.Enabled)
        {
            RecordCacheBypass(CacheCategory.Indicators);

            return await innerProvider.GetIndicatorsAsync(
                cancellationToken);
        }

        var indicators = await GetOrCreateAsync(
            category: CacheCategory.Indicators,
            key: CacheKeys.Indicators(Prefix),
            factory: async ct =>
            {
                var result = await innerProvider
                    .GetIndicatorsAsync(ct);

                return result.ToArray();
            },
            entryOptions: policy.Indicators,
            tags:
            [
                CacheTags.All(Prefix),
                CacheTags.Indicators(Prefix)
            ],
            cancellationToken: cancellationToken);

        return Array.AsReadOnly(indicators);
    }

    public async Task<EconomicIndicator?> GetIndicatorAsync(
        string indicatorCode,
        CancellationToken cancellationToken = default)
    {
        var normalizedCode = Normalize(indicatorCode);

        if (!settings.Enabled)
        {
            RecordCacheBypass(CacheCategory.Indicator);

            return await innerProvider.GetIndicatorAsync(
                normalizedCode,
                cancellationToken);
        }

        return await GetResourceAsync(
            category: CacheCategory.Indicator,
            key: CacheKeys.Indicator(
                Prefix,
                normalizedCode),
            factory: async ct =>
            {
                // Reuse the cached indicator catalog.
                var indicators = await GetIndicatorsAsync(ct);

                return indicators.FirstOrDefault(indicator =>
                    string.Equals(
                        indicator.Code,
                        normalizedCode,
                        StringComparison.OrdinalIgnoreCase));
            },
            tags:
            [
                CacheTags.All(Prefix),
                CacheTags.Indicators(Prefix)
            ],
            cancellationToken: cancellationToken);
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
            RecordCacheBypass(CacheCategory.Observations);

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
            category: CacheCategory.Observations,
            key: key,
            factory: ct => innerProvider.GetObservationsAsync(
                normalizedCountries,
                normalizedIndicator,
                startYear,
                endYear,
                ct),
            entryOptions: policy.Observations,
            tags:
            [
                CacheTags.All(Prefix),
                CacheTags.Observations(Prefix)
            ],
            cancellationToken: cancellationToken);

        // Protect the cached observation collection
        // from accidental mutation by consumers.
        return series with
        {
            Observations = Array.AsReadOnly(
                series.Observations.ToArray())
        };
    }


    private async Task<T> GetOrCreateAsync<T>(
        CacheCategory category,
        string key,
        Func<CancellationToken, Task<T>> factory,
        HybridCacheEntryOptions entryOptions,
        string[] tags,
        CancellationToken cancellationToken)
    {
        using var activity = telemetry.ActivitySource
            .StartActivity(
                "cache.lookup",
                ActivityKind.Internal);

        // Explicitly capture the parent context.
        var parentContext =
            activity?.Context ??
            Activity.Current?.Context ??
            default;

        var categoryName = category.ToString();

        activity?.SetTag(
            "cache.category",
            categoryName);

        var stopwatch = Stopwatch.StartNew();

        var metricTags = new TagList
        {
            { "cache.category", categoryName }
        };

        telemetry.Requests.Add(1, metricTags);

        var factoryExecuted = 0;

        var outcome = CacheLookupOutcome.Unknown;

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            var result = await cache.GetOrCreateAsync<T>(
                key,
                async ct =>
                {
                    Interlocked.Exchange(
                        ref factoryExecuted, 1);

                    return await ExecuteFactoryAsync(
                        category,
                        factory,
                        parentContext,
                        ct);
                },
                options: entryOptions,
                tags: tags,
                cancellationToken: cancellationToken);

            outcome = Volatile.Read(ref factoryExecuted) == 1
                ? CacheLookupOutcome.FactoryExecuted
                : CacheLookupOutcome.HitOrCoalesced;

            activity?.SetStatus(ActivityStatusCode.Ok);

            return result;
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            outcome = CacheLookupOutcome.Cancelled;

            throw;
        }
        catch (Exception exception)
        {
            outcome = CacheLookupOutcome.Failed;

            telemetry.Failures.Add(1, metricTags);

            activity?.SetStatus(
                ActivityStatusCode.Error,
                outcome.ToString());

            logger.LogError(
                exception,
                "Cache lookup failed for {CacheCategory}.",
                category);

            throw;
        }
        finally
        {
            stopwatch.Stop();

            var outcomeTags = new TagList
            {
                { "cache.category", categoryName },
                { "cache.outcome", outcome.ToString() }
            };

            telemetry.LookupDuration.Record(
                stopwatch.Elapsed.TotalMilliseconds,
                outcomeTags);

            activity?.SetTag(
                "cache.outcome",
                outcome.ToString());

            logger.LogInformation(
                "Cache lookup completed. " +
                "Category: {Category}, " +
                "Outcome: {Outcome}, " +
                "Duration: {Duration}ms",
                category,
                outcome,
                stopwatch.Elapsed.TotalMilliseconds);
        }
    }



    private async Task<T> ExecuteFactoryAsync<T>(
        CacheCategory category,
        Func<CancellationToken, Task<T>> factory,
        ActivityContext parentContext,
        CancellationToken cancellationToken)
    {
        using var activity = telemetry.ActivitySource
            .StartActivity(
                "cache.factory",
                ActivityKind.Internal,
                parentContext);

        var categoryName = category.ToString();

        activity?.SetTag(
            "cache.category",
            categoryName);

        logger.LogDebug(
            "Factory activity created: {Created}, " +
            "Category: {Category}, " +
            "TraceId: {TraceId}, " +
            "SpanId: {SpanId}, " +
            "ParentSpanId: {ParentSpanId}",
            activity is not null,
            category,
            activity?.TraceId,
            activity?.SpanId,
            activity?.ParentSpanId);

        var tags = new TagList
        {
            { "cache.category", categoryName }
        };

        var stopwatch = Stopwatch.StartNew();

        telemetry.FactoryExecutions.Add(1, tags);
        telemetry.ActiveFactories.Add(1, tags);

        var outcome = CacheFactoryOutcome.Unknown;

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            var result = await factory(cancellationToken);

            outcome = CacheFactoryOutcome.Success;

            activity?.SetStatus(ActivityStatusCode.Ok);

            return result;
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            outcome = CacheFactoryOutcome.Cancelled;

            logger.LogDebug(
                "Cache factory cancelled. Category: {Category}",
                category);

            throw;
        }
        catch (Exception)
        {
            outcome = CacheFactoryOutcome.Failed;

            activity?.SetStatus(
                ActivityStatusCode.Error,
                outcome.ToString());

            throw;
        }
        finally
        {
            stopwatch.Stop();

            telemetry.ActiveFactories.Add(-1, tags);

            var outcomeTags = new TagList
            {
                { "cache.category", categoryName },
                { "cache.outcome", outcome.ToString() }
            };

            telemetry.FactoryDuration.Record(
                stopwatch.Elapsed.TotalMilliseconds,
                outcomeTags);

            activity?.SetTag(
                "cache.outcome",
                outcome.ToString());

            logger.LogDebug(
                "Cache factory completed. " +
                "Category: {Category}, " +
                "Outcome: {Outcome}, " +
                "Duration: {Duration}ms",
                category,
                outcome,
                stopwatch.Elapsed.TotalMilliseconds);
        }
    }

    private async Task<T?> GetResourceAsync<T>(
        CacheCategory category,
        string key,
        Func<CancellationToken, Task<T?>> factory,
        string[] tags,
        CancellationToken cancellationToken)
        where T : class
    {
        var entry = await GetOrCreateAsync(
            category: category,
            key: key,
            factory: async ct =>
            {
                var value = await factory(ct);

                if (value is null)
                {
                    logger.LogInformation(
                        "Resource not found. " +
                        "Caching negative result. " +
                        "Category: {Category}",
                        category);
                }

                return CacheEntry<T>.From(value);
            },
            entryOptions: policy.Negative,
            tags: tags,
            cancellationToken: cancellationToken);

        if (!entry.Found)
        {
            logger.LogDebug(
                "Resource unavailable. Category: {Category}",
                category);
        }

        return entry.Value;
    }

    private void RecordCacheBypass(CacheCategory category)
    {
        var categoryName = category.ToString();

        using var activity = telemetry.ActivitySource
            .StartActivity(
                "cache.bypass",
                ActivityKind.Internal);

        activity?.SetTag(
            "cache.category",
            categoryName);

        activity?.SetTag(
            "cache.outcome",
            "Bypassed");

        telemetry.Bypasses.Add(
            1,
            new KeyValuePair<string, object?>(
                "cache.category",
                categoryName));

        logger.LogDebug(
            "Cache bypassed because caching is disabled. " +
            "Category: {Category}",
            category);
    }

    private static string Normalize(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        return value.Trim().ToUpperInvariant();
    }
}
