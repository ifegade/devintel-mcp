namespace DevIntel.Semantics.Models;

[Flags]
public enum AnalyticalOperation
{
    None = 0,
    AbsoluteChange = 1 << 0,
    PercentageGrowth = 1 << 1,
    CompoundAnnualGrowthRate = 1 << 2,
    YearOverYearGrowth = 1 << 3,
    PercentagePointChange = 1 << 4,
    Comparison = 1 << 5,
    Ranking = 1 << 6,
    TrendAnalysis = 1 << 7,
    DescriptiveStatistics = 1 << 8,
    Correlation = 1 << 9,
    Forecasting = 1 << 10
}