using DevIntel.Analytics.Abstractions;
using DevIntel.Analytics.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DevIntel.Analytics;

public static class DependencyInjection
{
    public static IServiceCollection AddAnalytics(
        this IServiceCollection services)
    {
        services.AddScoped<
            IIndicatorAnalyticsService,
            IndicatorAnalyticsService>();

        return services;
    }
}