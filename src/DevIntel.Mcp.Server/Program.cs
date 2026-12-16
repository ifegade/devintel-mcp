using DevIntel.Providers.WorldBank;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddWorldBankProvider(
    builder.Configuration);

await builder.Build().RunAsync();