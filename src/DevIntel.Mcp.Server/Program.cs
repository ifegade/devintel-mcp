
using DevIntel.Analytics;
using DevIntel.Application;
using DevIntel.Application.Absractions;
using DevIntel.Application.Services;
using DevIntel.Infrastructure;
using DevIntel.Mcp.Server;
using DevIntel.Mcp.Server.Observability;
using DevIntel.Providers.WorldBank;
using DevIntel.Semantics;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

var builder = WebApplication.CreateBuilder(args);

builder.AddObservability();

builder.Services.AddApplication();

builder.Services.AddWorldBankProvider(
    builder.Configuration);

builder.Services.AddInfrastructure(
    builder.Configuration);

builder.Services.AddSemantics();

builder.Services.AddAnalytics();

builder.Services.AddMcpInfrastructure();
// Register MCP server and discover tools.
builder.Services
    .AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

var app = builder.Build();


app.MapMcp("/mcp");

app.MapGet("/", () => new
{
    Name = "DevIntel MCP",
    Version = "0.1.0",
    Description = "Global Development Intelligence",
    Endpoint = "/mcp"
});

app.Run();
