namespace DevIntel.Application.Models;

public sealed record IndicatorSeries(
    string Provider,
    string SourceId,
    DateOnly? LastUpdated,
    DateTimeOffset RetrievedAt,
    IReadOnlyList<IndicatorObservation> Observations
);