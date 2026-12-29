using DevIntel.Semantics.Definitions;
using DevIntel.Semantics.Models;
using DevIntel.Semantics.Registries;

namespace DevIntel.Tests;

public sealed class IndicatorSemanticsRegistryTests
{
    private readonly IndicatorSemanticsRegistry _registry =
        new(
            WorldBankIndicatorDefinitions.GetDefinitions(),
            "1.0.0");

    [Fact]
    public void Get_KnownIndicator_ReturnsSemantics()
    {
        var identity = new IndicatorIdentity(
            "WorldBank", "2", "NY.GDP.MKTP.CD");

        var result = _registry.Get(identity);

        Assert.NotNull(result);

        Assert.Equal(
            MeasurementType.MonetaryValue,
            result.MeasurementType);

        Assert.Equal(
            PriceBasis.CurrentPrices,
            result.PriceBasis);
    }

    [Fact]
    public void Supports_Gdp_AllowsPercentageGrowth()
    {
        var identity = new IndicatorIdentity(
            "WorldBank", "2", "NY.GDP.MKTP.CD");

        Assert.True(_registry.Supports(
            identity,
            AnalyticalOperation.PercentageGrowth));
    }

    [Fact]
    public void Supports_Unemployment_RejectsCagr()
    {
        var identity = new IndicatorIdentity(
            "WorldBank", "2", "SL.UEM.TOTL.ZS");

        Assert.False(_registry.Supports(
            identity,
            AnalyticalOperation.CompoundAnnualGrowthRate));
    }

    [Fact]
    public void Supports_Unemployment_AllowsPercentagePointChange()
    {
        var identity = new IndicatorIdentity(
            "WorldBank", "2", "SL.UEM.TOTL.ZS");

        Assert.True(_registry.Supports(
            identity,
            AnalyticalOperation.PercentagePointChange));
    }

    [Fact]
    public void Get_UnknownIndicator_ReturnsNull()
    {
        var identity = new IndicatorIdentity(
            "WorldBank", "2", "UNKNOWN");

        Assert.Null(_registry.Get(identity));
    }

    [Fact]
    public void Supports_UnknownIndicator_ReturnsFalse()
    {
        var identity = new IndicatorIdentity(
            "WorldBank", "2", "UNKNOWN");

        Assert.False(_registry.Supports(
            identity,
            AnalyticalOperation.PercentageGrowth));
    }

    [Fact]
    public void Get_NormalizesIndicatorIdentity()
    {
        var identity = new IndicatorIdentity(
            " worldbank ", "2", "ny.gdp.mktp.cd");

        Assert.NotNull(_registry.Get(identity));
    }

    [Fact]
    public void Get_DifferentSource_ReturnsNull()
    {
        var identity = new IndicatorIdentity(
            "WorldBank", "99", "NY.GDP.MKTP.CD");

        Assert.Null(_registry.Get(identity));
    }

    [Fact]
    public void Constructor_DuplicateDefinitions_Throws()
    {
        var definition = WorldBankIndicatorDefinitions
            .GetDefinitions()
            .First();

        Assert.Throws<InvalidOperationException>(() =>
            new IndicatorSemanticsRegistry(
                [definition, definition],
                "1.0.0"));
    }
}