using DevIntel.Semantics.Models;

namespace DevIntel.Semantics.Definitions;

public static class WorldBankIndicatorDefinitions
{
    public const string Provider = "WorldBank";

    public const string SourceId = "2";

    private const AnalyticalOperation LevelGrowthOperations =
        AnalyticalOperation.AbsoluteChange |
        AnalyticalOperation.PercentageGrowth |
        AnalyticalOperation.CompoundAnnualGrowthRate |
        AnalyticalOperation.YearOverYearGrowth;

    private const AnalyticalOperation RateChangeOperations =
        AnalyticalOperation.PercentagePointChange;

    public static IReadOnlyCollection<IndicatorSemantics>
        GetDefinitions()
    {
        return Array.AsReadOnly(
            new IndicatorSemantics[]
            {
                new(
                    identity: new IndicatorIdentity(
                        Provider,
                        SourceId,
                        "NY.GDP.MKTP.CD"),

                    indicatorName: "GDP (current US$)",

                    description:
                        "Gross domestic product measured " +
                        "in current US dollars.",

                    measurementType:
                        MeasurementType.MonetaryValue,

                    unit: "USD",

                    priceBasis:
                        PriceBasis.CurrentPrices,

                    frequency:
                        ObservationFrequency.Annual,

                    supportedOperations:
                        LevelGrowthOperations,

                    limitations:
                    [
                        "Growth represents nominal GDP growth.",
                        "Values are not adjusted for inflation.",
                        "Exchange rate movements may affect " +
                        "growth measured in US dollars."
                    ]),

                new(
                    identity: new IndicatorIdentity(
                        Provider,
                        SourceId,
                        "NY.GDP.MKTP.KD"),

                    indicatorName: "GDP (constant US$)",

                    description:
                        "Gross domestic product measured " +
                        "using constant prices.",

                    measurementType:
                        MeasurementType.MonetaryValue,

                    unit: "Constant USD",

                    priceBasis:
                        PriceBasis.ConstantPrices,

                    frequency:
                        ObservationFrequency.Annual,

                    supportedOperations:
                        LevelGrowthOperations,

                    limitations:
                    [
                        "Constant prices account for price changes.",
                        "Reference periods and historical values " +
                        "may be revised by the provider."
                    ]),

                new(
                    identity: new IndicatorIdentity(
                        Provider,
                        SourceId,
                        "SP.POP.TOTL"),

                    indicatorName: "Population, total",

                    description:
                        "Total population of an economy.",

                    measurementType:
                        MeasurementType.Count,

                    unit: "Persons",

                    priceBasis:
                        PriceBasis.NotApplicable,

                    frequency:
                        ObservationFrequency.Annual,

                    supportedOperations:
                        LevelGrowthOperations,

                    limitations:
                    [
                        "Population estimates may be revised.",
                        "Population growth does not directly " +
                        "measure economic development."
                    ]),

                new(
                    identity: new IndicatorIdentity(
                        Provider,
                        SourceId,
                        "SL.UEM.TOTL.ZS"),

                    indicatorName:
                        "Unemployment, total (% of total labor force)",

                    description:
                        "Unemployment as a percentage " +
                        "of the total labor force.",

                    measurementType:
                        MeasurementType.Percentage,

                    unit: "%",

                    priceBasis:
                        PriceBasis.NotApplicable,

                    frequency:
                        ObservationFrequency.Annual,

                    supportedOperations:
                        RateChangeOperations,

                    limitations:
                    [
                        "Prefer percentage-point changes " +
                        "when describing unemployment movements.",

                        "Cross-country comparisons may be " +
                        "affected by methodological differences."
                    ])
            });
    }
}