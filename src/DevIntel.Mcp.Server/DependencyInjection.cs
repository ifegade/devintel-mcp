using DevIntel.Mcp.Server.Abstractions;
using DevIntel.Mcp.Server.Execution;
using Microsoft.Extensions.DependencyInjection;

namespace DevIntel.Mcp.Server;

public static class DependencyInjection
{
    public static IServiceCollection AddMcpInfrastructure(
        this IServiceCollection services)
    {
        services.AddSingleton<
            IMcpToolExecutor,
            McpToolExecutor>();

        return services;
    }
}