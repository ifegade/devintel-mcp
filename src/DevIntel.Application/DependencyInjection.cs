using DevIntel.Application.Absractions;
using DevIntel.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DevIntel.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
        services.AddScoped<
            IIndicatorObservationService,
            IndicatorObservationService>();

        return services;
    }
}