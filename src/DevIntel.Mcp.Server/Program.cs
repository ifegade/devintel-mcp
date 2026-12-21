
using DevIntel.Application;
using DevIntel.Application.Absractions;
using DevIntel.Application.Services;
using DevIntel.Providers.WorldBank;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();

builder.Services.AddWorldBankProvider(
    builder.Configuration);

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
