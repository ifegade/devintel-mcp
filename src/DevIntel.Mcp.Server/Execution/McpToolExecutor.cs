using System.Diagnostics;
using DevIntel.Application.Exception;
using DevIntel.Mcp.Server.Abstractions;
using DevIntel.Mcp.Server.Factory;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;

namespace DevIntel.Mcp.Server.Execution;

public sealed class McpToolExecutor(
    ILogger<McpToolExecutor> logger)
    : IMcpToolExecutor
{
    public async Task<CallToolResult> ExecuteAsync<T>(
        string toolName,
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(toolName);
        ArgumentNullException.ThrowIfNull(operation);

        using var scope = logger.BeginScope(
            new Dictionary<string, object>
            {
                ["ToolName"] = toolName
            });

        var stopwatch = Stopwatch.StartNew();

        var outcome = "Unknown";

        logger.LogInformation(
            "MCP tool execution started: {ToolName}",
            toolName);

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            var result = await operation(cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            var response = McpToolResultFactory
                .CreateToolSuccess(result);

            outcome = "Success";

            return response;
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            outcome = "Cancelled";

            logger.LogDebug(
                "MCP tool execution cancelled: {ToolName}",
                toolName);

            throw;
        }
        catch (ResourceNotFoundException exception)
        {
            outcome = "ResourceNotFound";

            logger.LogInformation(
                "Resource not found in {ToolName}: {Message}",
                toolName,
                exception.Message);

            return McpToolResultFactory.CreateToolError(
                CreateResourceNotFoundMessage(exception));
        }
        catch (ArgumentException exception)
        {
            outcome = "ValidationError";

            logger.LogWarning(
                "Validation failed in {ToolName}: {Message}",
                toolName,
                exception.Message);

            return McpToolResultFactory.CreateToolError(
                exception.Message);
        }
        catch (DataIntegrityException exception)
        {
            outcome = "DataIntegrityError";

            logger.LogError(
                exception,
                "Data integrity failure in {ToolName}",
                toolName);

            return McpToolResultFactory.CreateToolError(
                "The retrieved data failed integrity validation. " +
                "The operation could not be completed reliably.");
        }
        catch (TimeoutException exception)
        {
            outcome = "Timeout";

            logger.LogWarning(
                exception,
                "MCP tool execution timed out: {ToolName}",
                toolName);

            return McpToolResultFactory.CreateToolError(
                "The operation timed out. Please retry.");
        }
        catch (HttpRequestException exception)
        {
            outcome = "ProviderError";

            logger.LogError(
                exception,
                "External data request failed in {ToolName}",
                toolName);

            return McpToolResultFactory.CreateToolError(
                "The external data provider could not complete " +
                "the request. Please retry later.");
        }
        catch (Exception exception)
        {
            outcome = "UnexpectedError";

            logger.LogError(
                exception,
                "Unexpected error executing {ToolName}",
                toolName);

            return McpToolResultFactory.CreateToolError(
                "An unexpected error occurred while " +
                "executing the requested tool.");
        }
        finally
        {
            stopwatch.Stop();

            logger.LogInformation(
                "MCP tool execution completed. " +
                "Tool: {ToolName}, " +
                "Outcome: {Outcome}, " +
                "Duration: {ElapsedMilliseconds}ms",
                toolName,
                outcome,
                stopwatch.Elapsed.TotalMilliseconds);
        }
    }

    private static string CreateResourceNotFoundMessage(
        ResourceNotFoundException exception)
    {
        return exception.ResourceType.ToUpperInvariant() switch
        {
            "INDICATOR" =>
                $"{exception.Message} " +
                "Use search_indicators to discover a valid indicator code.",

            "COUNTRY" =>
                $"{exception.Message} " +
                "Use get_countries to discover a valid country code.",

            _ => exception.Message
        };
    }
}