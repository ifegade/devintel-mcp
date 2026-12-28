using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace DevIntel.Infrastructure.Observability;

public sealed class CacheTelemetry : IDisposable
{
    public const string MeterName = "DevIntel.Cache";

    public const string ActivitySourceName = "DevIntel.Cache";

    private readonly Meter _meter = new(MeterName);

    public ActivitySource ActivitySource { get; } =
        new(ActivitySourceName);

    public Counter<long> Requests { get; }

    public Counter<long> FactoryExecutions { get; }

    public Counter<long> Failures { get; }

    public Counter<long> Bypasses { get; }

    public UpDownCounter<long> ActiveFactories { get; }

    public Histogram<double> LookupDuration { get; }

    public Histogram<double> FactoryDuration { get; }

    public CacheTelemetry()
    {
        Requests = _meter.CreateCounter<long>(
            "devintel.cache.requests",
            unit: "{request}",
            description: "Total cache lookup requests.");

        FactoryExecutions = _meter.CreateCounter<long>(
            "devintel.cache.factory.executions",
            unit: "{execution}",
            description: "Underlying cache factory executions.");

        Failures = _meter.CreateCounter<long>(
            "devintel.cache.failures",
            unit: "{failure}",
            description: "Failed cache lookup operations.");

        Bypasses = _meter.CreateCounter<long>(
            "devintel.cache.bypasses",
            unit: "{request}",
            description: "Requests bypassing the cache.");

        ActiveFactories = _meter.CreateUpDownCounter<long>(
            "devintel.cache.factory.active",
            unit: "{execution}",
            description: "Currently executing cache factories.");

        LookupDuration = _meter.CreateHistogram<double>(
            "devintel.cache.lookup.duration",
            unit: "ms",
            description: "Cache lookup duration.");

        FactoryDuration = _meter.CreateHistogram<double>(
            "devintel.cache.factory.duration",
            unit: "ms",
            description: "Underlying cache factory duration.");
    }

    public void Dispose()
    {
        ActivitySource.Dispose();
        _meter.Dispose();
    }
}