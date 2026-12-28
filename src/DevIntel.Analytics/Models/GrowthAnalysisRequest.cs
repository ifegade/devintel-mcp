namespace DevIntel.Analytics.Models;

public sealed record GrowthAnalysisRequest(
        IReadOnlyCollection<string> CountryCodes,
        string IndicatorCode,
        int StartYear,
        int EndYear
    );