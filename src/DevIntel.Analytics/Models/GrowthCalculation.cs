namespace DevIntel.Analytics.Models;

public sealed record GrowthCalculation(
    decimal? AbsoluteChange,
    decimal? PercentageGrowth,
    decimal? CompoundAnnualGrowthRate,
    GrowthStatus Status,
    string? Message);