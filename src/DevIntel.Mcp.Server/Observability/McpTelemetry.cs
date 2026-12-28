using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace DevIntel.Mcp.Server.Observability;

public sealed class McpTelemetry : IDisposable
{
    public const string MeterName = "DevIntel.Mcp";
    public const string ActivitySourceName = "DevIntel.Mcp";

    private readonly Meter _meter = new(MeterName);

    public ActivitySource ActivitySource { get; } =
        new(ActivitySourceName);

    public Counter<long> ToolInvocations { get; }

    public Counter<long> ToolFailures { get; }

    public Counter<long> ToolCancellations { get; }

    public UpDownCounter<long> ActiveExecutions { get; }

    public Histogram<double> ToolDuration { get; }

    public McpTelemetry()
    {
        ToolInvocations = _meter.CreateCounter<long>(
            name: "devintel.mcp.tool.invocations",
            unit: "{invocation}",
            description: "Total MCP tool invocations.");

        ToolFailures = _meter.CreateCounter<long>(
            name: "devintel.mcp.tool.failures",
            unit: "{failure}",
            description: "Total unsuccessful MCP tool executions.");

        ToolCancellations = _meter.CreateCounter<long>(
            name: "devintel.mcp.tool.cancellations",
            unit: "{cancellation}",
            description: "Total cancelled MCP tool executions.");

        ActiveExecutions = _meter.CreateUpDownCounter<long>(
            name: "devintel.mcp.tool.active",
            unit: "{execution}",
            description: "Currently executing MCP tools.");

        ToolDuration = _meter.CreateHistogram<double>(
            name: "devintel.mcp.tool.duration",
            unit: "ms",
            description: "MCP tool execution duration.");
    }

    public void Dispose()
    {
        ActivitySource.Dispose();
        _meter.Dispose();
    }
}