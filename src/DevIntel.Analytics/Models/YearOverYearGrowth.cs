namespace DevIntel.Analytics.Models;

public sealed record YearOverYearGrowth(
    int PreviousYear,
    int CurrentYear,
    decimal? PreviousValue,
    decimal? CurrentValue,
    decimal? GrowthPercentage,
    GrowthStatus Status);