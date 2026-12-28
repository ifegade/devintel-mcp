using DevIntel.Analytics.Calculators;
using DevIntel.Analytics.Models;

namespace DevIntel.Analytics.Tests;

public sealed class GrowthCalculatorTests
{
    [Theory]
    [InlineData(100, 150, 50)]
    [InlineData(100, 80, -20)]
    [InlineData(100, 100, 0)]
    [InlineData(100, 0, -100)]
    [InlineData(50, 100, 100)]
    public void PercentageGrowth_ReturnsExpectedResult(
        int start,
        int end,
        int expected)
    {
        var result =
            GrowthCalculator.CalculatePercentageGrowth(
                start, end);

        Assert.Equal((decimal)expected, result);
    }
    
    
    [Fact]
    public void Cagr_ReturnsExpectedResult()
    {
        var result =
            GrowthCalculator
                .CalculateCompoundAnnualGrowthRate(
                    100m, 150m, 5);

        Assert.InRange(result, 8.4471m, 8.4473m);
    }
    [Fact]
    public void Calculate_WithMissingValue_ReturnsInsufficientData()
    {
        var result =
            GrowthCalculator.Calculate(100m, null, 5);

        Assert.Equal(
            GrowthStatus.InsufficientData,
            result.Status);

        Assert.Null(result.PercentageGrowth);
        Assert.Null(result.CompoundAnnualGrowthRate);
    }
    
    [Fact]
    public void Calculate_WithZeroBaseline_ReturnsInvalidBaseline()
    {
        var result =
            GrowthCalculator.Calculate(0m, 100m, 5);

        Assert.Equal(
            GrowthStatus.InvalidBaseline,
            result.Status);

        Assert.Equal(100m, result.AbsoluteChange);
        Assert.Null(result.PercentageGrowth);
    }
    [Fact]
    public void Calculate_WithNegativeBaseline_ReturnsInvalidBaseline()
    {
        var result =
            GrowthCalculator.Calculate(-100m, 150m, 5);

        Assert.Equal(
            GrowthStatus.InvalidBaseline,
            result.Status);

        Assert.Null(result.CompoundAnnualGrowthRate);
    }

    [Fact]
    public void Calculate_WithZeroEndingValue_ReturnsTotalLoss()
    {
        var result =
            GrowthCalculator.Calculate(100m, 0m, 5);

        Assert.Equal(GrowthStatus.Complete, result.Status);
        Assert.Equal(-100m, result.PercentageGrowth);
        Assert.Equal(-100m, result.CompoundAnnualGrowthRate);
    }

    [Fact]
    public void Calculate_WithInvalidPeriod_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => GrowthCalculator.Calculate(
                100m, 150m, 0));
    }

    [Fact]
    public void YearOverYear_ReturnsExpectedGrowth()
    {
        var result =
            GrowthCalculator.CalculateYearOverYear(
                2023, 100m,
                2024, 120m);

        Assert.Equal(20m, result.GrowthPercentage);
        Assert.Equal(GrowthStatus.Complete, result.Status);
    }

    [Fact]
    public void YearOverYear_WithNonConsecutiveYears_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => GrowthCalculator.CalculateYearOverYear(
                2020, 100m,
                2024, 150m));
    }

    [Fact]
    public void Calculate_IsDeterministic()
    {
        var first =
            GrowthCalculator.Calculate(100m, 150m, 5);

        var second =
            GrowthCalculator.Calculate(100m, 150m, 5);

        Assert.Equal(first, second);
    }
}