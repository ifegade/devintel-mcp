
using System.ComponentModel;
using DevIntel.Application.Absractions;
using DevIntel.Application.Models;
using DevIntel.Mcp.Server.Contracts;
using ModelContextProtocol.Server;

namespace DevIntel.Mcp.Server.Tools;

[McpServerToolType]
public sealed class IndicatorTools(
    IDevelopmentDataProvider provider)
{
    [McpServerTool(Name = "search_indicators")]
    [Description(
        "Search for economic and development indicators " +
        "by keyword or indicator code. Use this tool before " +
        "retrieving observations when the indicator code " +
        "is unknown.")]
    public async Task<IReadOnlyList<IndicatorSearchResult>>
        SearchIndicatorsAsync(
            [Description(
                "Search term such as GDP, inflation, " +
                "population, electricity or unemployment.")]
            string query,

            [Description(
                "Maximum number of matching indicators. " +
                "Default is 20.")]
            int limit = 20,

            CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(limit, 100);

        query = query.Trim();

        var indicators = await provider.GetIndicatorsAsync(
            cancellationToken);

        return indicators
            .Where(indicator =>
                indicator.Code.Contains(
                    query,
                    StringComparison.OrdinalIgnoreCase) ||
                indicator.Name.Contains(
                    query,
                    StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(indicator =>
                indicator.Code.Equals(
                    query,
                    StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(indicator =>
                indicator.Name.StartsWith(
                    query,
                    StringComparison.OrdinalIgnoreCase))
            .ThenBy(indicator => indicator.Name)
            .Take(limit)
            .Select(indicator => new IndicatorSearchResult(
                indicator.Code,
                indicator.Name,
                indicator.Unit,
                indicator.SourceName))
            .ToArray();
    }

    [McpServerTool(Name = "get_indicator_metadata")]
    [Description(
        "Retrieve the definition, measurement unit, " +
        "methodology and source of an economic indicator. " +
        "Use this tool to understand what an indicator " +
        "measures before interpreting or comparing its values.")]
    public async Task<EconomicIndicator?> GetIndicatorMetadataAsync(
        [Description(
            "World Bank indicator code. " +
            "Example: NY.GDP.MKTP.CD.")]
        string indicatorCode,

        CancellationToken cancellationToken = default)
    {
        return await provider.GetIndicatorAsync(
            indicatorCode,
            cancellationToken);
    }

    [McpServerTool(Name = "get_indicator_observations")]
    [Description(
        "Retrieve historical annual observations for an " +
        "economic or development indicator across one or " +
        "more countries. Missing observations are returned " +
        "as null and must not be interpreted as zero.")]
    public async Task<IndicatorSeries>
        GetIndicatorObservationsAsync(
            [Description(
                "Country codes such as NGA, GHA, KEN or USA.")]
            string[] countryCodes,

            [Description(
                "Indicator code obtained from search_indicators.")]
            string indicatorCode,

            [Description("First year of the requested period.")]
            int startYear,

            [Description("Last year of the requested period.")]
            int endYear,

            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(countryCodes);

        if (countryCodes.Length is 0 or > 20)
        {
            throw new ArgumentException(
                "Provide between 1 and 20 country codes.",
                nameof(countryCodes));
        }

        if (startYear < 1900 ||
            endYear > 2100 ||
            startYear > endYear)
        {
            throw new ArgumentException(
                "Invalid year range.");
        }

        var requestedObservations =
            countryCodes.Length * (endYear - startYear + 1);

        if (requestedObservations > 500)
        {
            throw new ArgumentException(
                "Request exceeds the maximum of 500 " +
                "observations. Reduce the country count " +
                "or date range.");
        }

        return await provider.GetObservationsAsync(
            countryCodes,
            indicatorCode,
            startYear,
            endYear,
            cancellationToken);
    }
}
