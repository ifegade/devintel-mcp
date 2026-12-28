
using System.ComponentModel;
using DevIntel.Application.Absractions;
using DevIntel.Application.Models;
using DevIntel.Mcp.Server.Abstractions;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace DevIntel.Mcp.Server.Tools;

[McpServerToolType]
public sealed class CountryTools(
    IDevelopmentDataProvider provider,
    IMcpToolExecutor executor)
{
    [McpServerTool(Name = "get_countries")]
    [Description(
        "Retrieve available countries and economies. " +
        "Use this tool to discover valid country codes, " +
        "regions and income classifications.")]
    public async Task<CallToolResult>  GetCountriesAsync(
        [Description(
            "Optional country name or country code to search for.")]
        string search = "",

        [Description(
            "Maximum number of countries to return. Default is 50.")]
        int limit = 50,

        CancellationToken cancellationToken = default)
    {
        return await executor.ExecuteAsync(toolName: "get_countries",
            async ct =>
            {
                ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);
                ArgumentOutOfRangeException.ThrowIfGreaterThan(limit, 300);

                var countries = await provider.GetCountriesAsync(ct);

                return countries
                    .Where(country =>
                        string.IsNullOrWhiteSpace(search) ||
                        country.Name.Contains(
                            search,
                            StringComparison.OrdinalIgnoreCase) ||
                        country.Code.Equals(
                            search,
                            StringComparison.OrdinalIgnoreCase) ||
                        country.Iso2Code.Equals(
                            search,
                            StringComparison.OrdinalIgnoreCase))
                    .OrderBy(country => country.Name)
                    .Take(limit)
                    .ToArray();
            },
            cancellationToken);
    }

    [McpServerTool(Name = "get_country")]
    [Description(
        "Retrieve information about a specific country, " +
        "including its region, income classification " +
        "and capital city.")]
    public async Task<CallToolResult>  GetCountryAsync(
        [Description(
            "Two-letter or three-letter country code. " +
            "Examples: NG, NGA, USA, GBR.")]
        string countryCode,

        CancellationToken cancellationToken = default)
    {
        return await executor.ExecuteAsync(toolName: "get_country",
            async ct => await provider.GetCountryAsync(countryCode,ct), cancellationToken);
    }
}
