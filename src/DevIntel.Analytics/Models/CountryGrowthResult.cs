namespace DevIntel.Analytics.Models;

public sealed record CountryGrowthResult(
    string CountryCode,
    int StartYear,
    int EndYear,
    decimal? StartValue,
    decimal? EndValue,
    decimal? AbsoluteChange,
    decimal? TotalGrowthPercentage,
    decimal? CompoundAnnualGrowthRate,
    int ExpectedObservations,
    int AvailableObservations,
    decimal CompletenessPercentage,
    GrowthStatus Status,
    IReadOnlyList<YearOverYearGrowth> YearOverYearGrowth,
    IReadOnlyList<string> Warnings);