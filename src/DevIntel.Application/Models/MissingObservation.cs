using DevIntel.Application.Enums;

namespace DevIntel.Application.Models;

public sealed record MissingObservation(
    string CountryCode,
    string Period,
    MissingObservationReason Reason
);