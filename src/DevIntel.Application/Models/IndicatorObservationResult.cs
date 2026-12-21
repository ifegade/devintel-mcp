using DevIntel.Application.Enums;

namespace DevIntel.Application.Models;

public sealed record IndicatorObservationResult(
    ObservationAvailability Status,
    string IndicatorCode,
    string IndicatorName,
    string Provider,
    string SourceId,
    DateOnly? LastUpdated,
    DateTimeOffset RetrievedAt,
    int ExpectedObservations,
    int AvailableObservations,
    int MissingObservations,
    decimal CompletenessPercentage,
    IReadOnlyList<IndicatorObservation> Observations,
    IReadOnlyList<MissingObservation> Missing,
    string Message
);