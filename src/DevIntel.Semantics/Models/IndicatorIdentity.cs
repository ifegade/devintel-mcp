namespace DevIntel.Semantics.Models;

public sealed record IndicatorIdentity
{
    public string Provider { get; }

    public string SourceId { get; }

    public string IndicatorCode { get; }

    public IndicatorIdentity(
        string provider,
        string sourceId,
        string indicatorCode)
    {
        Provider = Normalize(provider);
        SourceId = Normalize(sourceId);
        IndicatorCode = Normalize(indicatorCode);
    }

    private static string Normalize(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        return value.Trim().ToUpperInvariant();
    }

    public override string ToString()
    {
        return $"{Provider}:{SourceId}:{IndicatorCode}";
    }
}