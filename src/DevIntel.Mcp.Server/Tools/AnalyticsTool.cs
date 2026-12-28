
using System.ComponentModel;
using DevIntel.Analytics.Abstractions;
using DevIntel.Analytics.Models;
using DevIntel.Mcp.Server.Abstractions;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace DevIntel.Mcp.Server.Tools;

[McpServerToolType]
public sealed class AnalyticsTools(
    IIndicatorAnalyticsService analyticsService,
    IMcpToolExecutor executor)
{
    [McpServerTool(
        Name = "calculate_indicator_growth",
        ReadOnly = true,
        Destructive = false,
        Idempotent = true,
        OpenWorld = true)]
    [Description(
        "Calculate deterministic economic indicator growth " +
        "for one or more countries over an annual period. " +
        "Returns absolute change, total percentage growth, " +
        "compound annual growth rate (CAGR), year-over-year " +
        "growth, data completeness and methodology limitations. " +
        "Use constant-price GDP for real economic growth. " +
        "Missing observations are not treated as zero.")]
    public Task<CallToolResult> CalculateIndicatorGrowthAsync(

        [Description(
            "ISO country codes. Examples: NGA, GHA, KEN. " +
            "Between 1 and 20 countries.")]
        string[] countryCodes,

        [Description(
            "World Bank indicator code. Examples: " +
            "NY.GDP.MKTP.KD for constant-price GDP or " +
            "SP.POP.TOTL for population.")]
        string indicatorCode,

        [Description("Starting year, inclusive.")]
        int startYear,

        [Description(
            "Ending year, inclusive. Must exceed startYear.")]
        int endYear,

        CancellationToken cancellationToken = default)
    {
        return executor.ExecuteAsync(
            "calculate_indicator_growth",
            ct =>
            {
                var request = new GrowthAnalysisRequest(
                    CountryCodes: countryCodes,
                    IndicatorCode: indicatorCode,
                    StartYear: startYear,
                    EndYear: endYear);

                return analyticsService.CalculateGrowthAsync(
                    request,
                    ct);
            },
            cancellationToken);
    }
}
