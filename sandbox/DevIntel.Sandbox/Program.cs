using DevIntel.Application.Absractions;
using DevIntel.Providers.WorldBank;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddWorldBankProvider(
    builder.Configuration);

using var host = builder.Build();

await host.StartAsync();

using var scope = host.Services.CreateScope();

var provider = scope.ServiceProvider
    .GetRequiredService<IDevelopmentDataProvider>();

using var cancellation = new CancellationTokenSource(
    TimeSpan.FromMinutes(2));

var result = await provider.GetObservationsAsync(
    countryCodes: ["NGA", "GHA", "KEN"],
    indicatorCode: "NY.GDP.MKTP.CD",
    startYear: 2020,
    endYear: 2025,
    cancellationToken: cancellation.Token);

Console.WriteLine($"Provider: {result.Provider}");
Console.WriteLine($"Source: {result.SourceId}");
Console.WriteLine($"Updated: {result.LastUpdated}");

foreach (var item in result.Observations)
{
    Console.WriteLine(
        $"{item.CountryName} | " +
        $"{item.Period} | " +
        $"{item.Value?.ToString("N2") ?? "Unavailable"}");
}

await host.StopAsync();