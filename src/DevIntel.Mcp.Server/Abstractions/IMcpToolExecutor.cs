using ModelContextProtocol.Protocol;

namespace DevIntel.Mcp.Server.Abstractions;

public interface IMcpToolExecutor
{
    Task<CallToolResult> ExecuteAsync<T>(
        string toolName,
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default);
}