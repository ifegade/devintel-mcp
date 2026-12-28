namespace DevIntel.Analytics.Models;

public sealed record GrowthAnalysisResult(
    string IndicatorCode,
    string IndicatorName,
    string Provider,
    string SourceId,
    DateOnly? LastUpdated,
    DateTimeOffset RetrievedAt,
    int StartYear,
    int EndYear,
    string MethodologyVersion,
    IReadOnlyList<CountryGrowthResult> Countries,
    IReadOnlyList<string> Limitations);