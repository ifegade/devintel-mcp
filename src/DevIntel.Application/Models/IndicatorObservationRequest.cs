namespace DevIntel.Application.Models;

public sealed record IndicatorObservationRequest(
    IReadOnlyCollection<string> CountryCodes,
    string IndicatorCode,
    int StartYear,
    int EndYear
);