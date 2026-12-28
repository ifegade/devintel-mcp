using DevIntel.Analytics.Models;

namespace DevIntel.Analytics.Calculators;

public static class GrowthCalculator
{
    public static GrowthCalculation Calculate(
        decimal? startValue,
        decimal? endValue,
        int numberOfYears)
    {
        ArgumentOutOfRangeException
            .ThrowIfNegativeOrZero(numberOfYears);

        if (!startValue.HasValue || !endValue.HasValue)
        {
            return new GrowthCalculation(
                AbsoluteChange: null,
                PercentageGrowth: null,
                CompoundAnnualGrowthRate: null,
                Status: GrowthStatus.InsufficientData,
                Message: "Starting or Ending value is missing."
            );
        }

        var start = startValue.Value;
        var end = endValue.Value;

        var absoluteChange = end - start;

        if (start <= 0 || end < 0)
        {
            return new GrowthCalculation(
                AbsoluteChange: absoluteChange,
                PercentageGrowth: null,
                CompoundAnnualGrowthRate: null,
                Status: GrowthStatus.InvalidBaseline,
                Message: "Growth Analysis requires a positive " +
                         "starting value and a non-negative ending value.");
        }

        return new GrowthCalculation(
            AbsoluteChange: absoluteChange,
            PercentageGrowth: CalculatePercentageGrowth(start, end),
            CompoundAnnualGrowthRate: CalculateCompoundAnnualGrowthRate(start, end, numberOfYears),
            Status: GrowthStatus.Complete,
            Message: null);
    }

    public static decimal CalculatePercentageGrowth(
        decimal startValue,
        decimal endValue)
    {
        ArgumentOutOfRangeException
            .ThrowIfNegativeOrZero(startValue);

        ArgumentOutOfRangeException
            .ThrowIfNegative(endValue);

        return (endValue - startValue) / startValue * 100m;
    }

    public static decimal CalculateCompoundAnnualGrowthRate(
        decimal startValue,
        decimal endValue,
        int numberOfYears)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(startValue);
        
        ArgumentOutOfRangeException.ThrowIfNegative(endValue);
        
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(numberOfYears);

        if (endValue == 0) return -100m;
        
        var ratio =
            (double)endValue / (double)startValue;

        var annualGrowth =
            Math.Pow(ratio, 1d / numberOfYears) - 1d;

        return (decimal)(annualGrowth * 100d);
    }
    
    public static YearOverYearGrowth CalculateYearOverYear(
        int previousYear,
        decimal? previousValue,
        int currentYear,
        decimal? currentValue)
    {
        if ((long)currentYear - previousYear != 1)
        {
            throw new ArgumentException(
                "Year-over-year growth requires consecutive years.");
        }

        var calculation = Calculate(
            previousValue,
            currentValue,
            numberOfYears: 1);

        return new YearOverYearGrowth(
            PreviousYear: previousYear,
            CurrentYear: currentYear,
            PreviousValue: previousValue,
            CurrentValue: currentValue,
            GrowthPercentage: calculation.PercentageGrowth,
            Status: calculation.Status);
    }
}