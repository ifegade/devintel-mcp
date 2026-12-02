namespace DevIntel.Application.Models;

public sealed record IndicatorObservation(
    string CountryCode,
    string CountryName,
    string IndicatorCode,
    string IndicatorName,
    string Period,
    decimal? Value,
    string Unit,
    string ObservationStatus
);