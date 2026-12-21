
using System.ComponentModel;
using DevIntel.Application.Absractions;
using DevIntel.Application.Exception;
using DevIntel.Application.Models;
using DevIntel.Mcp.Server.Contracts;
using DevIntel.Mcp.Server.Factory;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace DevIntel.Mcp.Server.Tools;

[McpServerToolType]
public sealed class IndicatorTools(
    IDevelopmentDataProvider provider,
    IIndicatorObservationService indicatorObservationService,
    ILogger<IndicatorTools> logger)
{
    private const int DefaultSearchLimit = 20;
    private const int MaxSearchLimit = 100;

    [McpServerTool(
        Name = "search_indicators",
        ReadOnly = true,
        Destructive = false,
        Idempotent = true,
        OpenWorld = true)]
    [Description(
        "Search economic and development indicators by name " +
        "or indicator code. Use this tool to discover valid " +
        "indicator codes before retrieving observations.")]
    public Task<CallToolResult> SearchIndicatorsAsync(
        [Description(
            "Search term such as GDP, inflation, population, " +
            "unemployment or foreign direct investment.")]
        string query,

        [Description(
            "Maximum number of results. " +
            "Default is 20 and maximum is 100.")]
        int limit = DefaultSearchLimit,

        CancellationToken cancellationToken = default)
    {
        return ExecuteAsync(
            "search_indicators",
            async ct =>
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(query);

                ArgumentOutOfRangeException.ThrowIfLessThan(
                    limit, 1);

                ArgumentOutOfRangeException.ThrowIfGreaterThan(
                    limit, MaxSearchLimit);

                var normalizedQuery = query.Trim();

                var indicators = await provider.GetIndicatorsAsync(ct);

                var matches = indicators
                    .Where(indicator =>
                        indicator.Code.Contains(
                            normalizedQuery,
                            StringComparison.OrdinalIgnoreCase) ||
                        indicator.Name.Contains(
                            normalizedQuery,
                            StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(indicator =>
                        indicator.Code.Equals(
                            normalizedQuery,
                            StringComparison.OrdinalIgnoreCase))
                    .ThenByDescending(indicator =>
                        indicator.Name.Equals(
                            normalizedQuery,
                            StringComparison.OrdinalIgnoreCase))
                    .ThenByDescending(indicator =>
                        indicator.Name.StartsWith(
                            normalizedQuery,
                            StringComparison.OrdinalIgnoreCase))
                    .ThenBy(
                        indicator => indicator.Name,
                        StringComparer.OrdinalIgnoreCase)
                    .ThenBy(
                        indicator => indicator.Code,
                        StringComparer.Ordinal)
                    .ToArray();

                var results = matches
                    .Take(limit)
                    .Select(indicator => new IndicatorSearchResult(
                        indicator.Code,
                        indicator.Name,
                        indicator.Unit,
                        indicator.SourceName))
                    .ToArray();

                return new
                {
                    Query = normalizedQuery,
                    TotalMatches = matches.Length,
                    ResultCount = results.Length,
                    HasMore = matches.Length > results.Length,
                    Indicators = results,
                    Message = results.Length == 0
                        ? "No matching indicators were found. " +
                          "Try a different or broader search term."
                        : $"{results.Length} matching indicators returned."
                };
            },
            cancellationToken);
    }

    // ---------------------------------------------------------
    // GET INDICATOR METADATA
    // ---------------------------------------------------------

    [McpServerTool(
        Name = "get_indicator_metadata",
        ReadOnly = true,
        Destructive = false,
        Idempotent = true,
        OpenWorld = true)]
    [Description(
        "Retrieve the name, definition, measurement unit " +
        "and source information for an economic indicator. " +
        "Use this tool before interpreting or comparing " +
        "economic observations.")]
    public Task<CallToolResult> GetIndicatorMetadataAsync(
        [Description(
            "World Bank indicator code. " +
            "Example: NY.GDP.MKTP.CD.")]
        string indicatorCode,

        CancellationToken cancellationToken = default)
    {
        return ExecuteAsync(
            "get_indicator_metadata",
            async ct =>
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(
                    indicatorCode);

                var normalizedCode = indicatorCode
                    .Trim()
                    .ToUpperInvariant();

                var indicator = await provider.GetIndicatorAsync(
                    normalizedCode,
                    ct);

                return indicator ??
                    throw new ResourceNotFoundException(
                        "Indicator",
                        normalizedCode);
            },
            cancellationToken);
    }

    // ---------------------------------------------------------
    // GET INDICATOR OBSERVATIONS
    // ---------------------------------------------------------

    [McpServerTool(
        Name = "get_indicator_observations",
        ReadOnly = true,
        Destructive = false,
        Idempotent = true,
        OpenWorld = true)]
    [Description(
        "Retrieve historical annual economic and development " +
        "observations for one or more countries. " +
        "Returns complete, partial or unavailable data status, " +
        "completeness percentage, missing observations " +
        "and source information. " +
        "Missing observations must never be interpreted as zero. " +
        "Do not invent or extrapolate missing values.")]
    public Task<CallToolResult> GetIndicatorObservationsAsync(
        [Description(
            "Two-letter or three-letter country codes. " +
            "Examples: NGA, GHA, KEN, USA. " +
            "Maximum of 20 countries.")]
        string[] countryCodes,

        [Description(
            "World Bank indicator code. " +
            "Use search_indicators if the code is unknown.")]
        string indicatorCode,

        [Description(
            "First year of the requested period, inclusive.")]
        int startYear,

        [Description(
            "Last year of the requested period, inclusive.")]
        int endYear,

        CancellationToken cancellationToken = default)
    {
        return ExecuteAsync(
            "get_indicator_observations",
            async ct =>
            {
                var request = new IndicatorObservationRequest(
                    CountryCodes: countryCodes,
                    IndicatorCode: indicatorCode,
                    StartYear: startYear,
                    EndYear: endYear);

                var result = await indicatorObservationService
                    .GetObservationsAsync(request, ct);

                logger.LogDebug(
                    "Indicator {IndicatorCode} retrieved with " +
                    "status {Status}. Available: {Available}, " +
                    "Expected: {Expected}, " +
                    "Completeness: {Completeness}",
                    result.IndicatorCode,
                    result.Status,
                    result.AvailableObservations,
                    result.ExpectedObservations,
                    result.CompletenessPercentage);

                return result;
            },
            cancellationToken);
    }


    private async Task<CallToolResult> ExecuteAsync<T>(
        string toolName,
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            var result = await operation(cancellationToken);

            return McpToolResultFactory.CreateToolSuccess(result);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            logger.LogDebug(
                "MCP tool {ToolName} was cancelled",
                toolName);

            throw;
        }
        catch (ResourceNotFoundException exception)
        {
            logger.LogInformation(
                "Resource not found in tool {ToolName}: {Message}",
                toolName,
                exception.Message);

            return HandleResourceNotFound(exception);
        }
        catch (ArgumentException exception)
        {
            logger.LogWarning(
                "Invalid request for tool {ToolName}: {Message}",
                toolName,
                exception.Message);

            return McpToolResultFactory.CreateToolError(
                exception.Message);
        }
        catch (DataIntegrityException exception)
        {
            logger.LogError(
                exception,
                "Data integrity failure in tool {ToolName}",
                toolName);

            return McpToolResultFactory.CreateToolError(
                "The data provider returned inconsistent data. " +
                "A reliable result cannot be produced.");
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(
                exception,
                "External data request failed in tool {ToolName}",
                toolName);

            return McpToolResultFactory.CreateToolError(
                "The external data request failed. " +
                "Data could not be retrieved.");
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Unexpected failure in tool {ToolName}",
                toolName);

            return McpToolResultFactory.CreateToolError(
                "An unexpected error occurred while executing " +
                "the requested tool.");
        }
    }

    private static CallToolResult HandleResourceNotFound(
        ResourceNotFoundException exception)
    {
        var guidance = exception.ResourceType switch
        {
            "Indicator" =>
                "Use search_indicators to discover " +
                "a valid indicator code.",

            "Country" =>
                "Use get_countries to discover " +
                "a valid country code.",

            _ =>
                "Verify the requested resource identifier."
        };

        return McpToolResultFactory.CreateToolError(
            $"{exception.Message} {guidance}");
    }
}
