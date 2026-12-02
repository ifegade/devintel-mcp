
using DevIntel.Application.Absractions;
using DevIntel.Providers.WorldBank.Clients;
using DevIntel.Providers.WorldBank.Configurations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DevIntel.Providers.WorldBank;

public static class DependencyInjection
{
    public static IServiceCollection AddWorldBankProvider(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<WorldBankOptions>()
            .Bind(
                configuration.GetSection(
                    WorldBankOptions.SectionName))
            .Validate(
                options =>
                    Uri.TryCreate(
                        options.BaseUrl,
                        UriKind.Absolute,
                        out var uri) &&
                    uri.Scheme == Uri.UriSchemeHttps &&
                    options.BaseUrl.EndsWith('/'),
                "World Bank URL must be HTTPS and end with /.")
            .Validate(
                options => options.PageSize is > 0 and <= 1000,
                "PageSize must be between 1 and 1000.")
            .Validate(
                options => options.MaxPages is > 0 and <= 1000,
                "Invalid MaxPages configuration.")
            .Validate(
                options => options.SourceId > 0,
                "SourceId must be positive.")
            .ValidateOnStart();

        services
            .AddHttpClient<
                IDevelopmentDataProvider,
                WorldBankApiClient>(
                (serviceProvider, client) =>
                {
                    var options = serviceProvider
                        .GetRequiredService<
                            IOptions<WorldBankOptions>>()
                        .Value;

                    client.BaseAddress = new Uri(options.BaseUrl);

                    client.Timeout = Timeout.InfiniteTimeSpan;

                    client.DefaultRequestHeaders.Accept.ParseAdd(
                        "application/json");

                    client.DefaultRequestHeaders.UserAgent.ParseAdd(
                        "DevIntel-MCP/1.0");
                })
            .AddStandardResilienceHandler(options =>
            {
                options.Retry.MaxRetryAttempts = 3;

                options.Retry.Delay =
                    TimeSpan.FromSeconds(1);

                options.Retry.UseJitter = true;

                options.AttemptTimeout.Timeout =
                    TimeSpan.FromSeconds(10);

                options.TotalRequestTimeout.Timeout =
                    TimeSpan.FromSeconds(45);

                options.CircuitBreaker.FailureRatio = 0.5;

                options.CircuitBreaker.MinimumThroughput = 10;

                options.CircuitBreaker.SamplingDuration =
                    TimeSpan.FromSeconds(30);

                options.CircuitBreaker.BreakDuration =
                    TimeSpan.FromSeconds(30);
            });

        return services;
    }
}
