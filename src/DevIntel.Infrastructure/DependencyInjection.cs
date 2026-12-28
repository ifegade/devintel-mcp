using DevIntel.Application.Absractions;
using DevIntel.Infrastructure.Caching;
using DevIntel.Infrastructure.Configurations;
using DevIntel.Infrastructure.Observability;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DevIntel.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddOptions<CachingOptions>()
            .Bind(configuration.GetSection(
                CachingOptions.SectionName))
            .Validate(options =>
                    !string.IsNullOrWhiteSpace(options.KeyPrefix) &&
                    options.MaximumPayloadBytes > 0 &&
                    options.MaximumKeyLength > 0 &&
                    options.CountryCatalogExpiration > TimeSpan.Zero &&
                    options.IndicatorCatalogExpiration > TimeSpan.Zero &&
                    options.MetadataExpiration > TimeSpan.Zero &&
                    options.ObservationExpiration > TimeSpan.Zero &&
                    options.NegativeExpiration > TimeSpan.Zero &&
                    options.LocalCacheExpiration > TimeSpan.Zero,
                "Invalid caching configuration.")
            .ValidateOnStart();

        var settings = configuration
                           .GetSection(CachingOptions.SectionName)
                           .Get<CachingOptions>()
                       ?? new CachingOptions();

        services.AddHybridCache(options =>
        {
            options.MaximumPayloadBytes =
                settings.MaximumPayloadBytes;

            options.MaximumKeyLength =
                settings.MaximumKeyLength;
        });
        
        services.AddSingleton<CacheTelemetry>();

        services.AddSingleton<CachePolicy>();

        services.Decorate<
            IDevelopmentDataProvider,
            CachedDevelopmentDataProvider>();

        return services;
    }
}