using DevIntel.Infrastructure.Configurations;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Options;

namespace DevIntel.Infrastructure.Caching;

public sealed class CachePolicy(
    IOptions<CachingOptions> options)
{
    private readonly CachingOptions settings = options.Value;

    public HybridCacheEntryOptions Countries =>
        Create(settings.CountryCatalogExpiration);

    public HybridCacheEntryOptions Indicators =>
        Create(settings.IndicatorCatalogExpiration);

    public HybridCacheEntryOptions Metadata =>
        Create(settings.MetadataExpiration);

    public HybridCacheEntryOptions Observations =>
        Create(settings.ObservationExpiration);

    public HybridCacheEntryOptions Negative =>
        Create(settings.NegativeExpiration);

    private HybridCacheEntryOptions Create(TimeSpan expiration)
    {
        var localExpiration =
            settings.LocalCacheExpiration < expiration
                ? settings.LocalCacheExpiration
                : expiration;

        return new HybridCacheEntryOptions
        {
            Expiration = expiration,
            LocalCacheExpiration = localExpiration
        };
    }
}