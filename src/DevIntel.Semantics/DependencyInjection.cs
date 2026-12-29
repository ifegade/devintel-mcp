using DevIntel.Semantics.Abstractions;
using DevIntel.Semantics.Definitions;
using DevIntel.Semantics.Registries;
using Microsoft.Extensions.DependencyInjection;

namespace DevIntel.Semantics;

public static class DependencyInjection
{
    public static IServiceCollection AddSemantics(
        this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        var registry = new IndicatorSemanticsRegistry(
            WorldBankIndicatorDefinitions.GetDefinitions(),
            version: "1.0.0");

        services.AddSingleton<IIndicatorSemanticsRegistry>(
            registry);

        return services;
    }
}