namespace DevIntel.Analytics.Policies;

public static class IndicatorAnalysisPolicy
{
    private static readonly HashSet<string> SupportedIndicators =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "NY.GDP.MKTP.CD",
            "NY.GDP.MKTP.KD",
            "NY.GDP.PCAP.CD",
            "NY.GDP.PCAP.KD",
            "SP.POP.TOTL",
            "NE.EXP.GNFS.CD",
            "NE.IMP.GNFS.CD"
        };

    public static bool SupportsGrowth(string indicatorCode)
    {
        return SupportedIndicators.Contains(indicatorCode);
    }

    public static IReadOnlyList<string> GetLimitations(string indicatorCode)
    {
        return indicatorCode.ToUpperInvariant() switch
        {
            "NY.GDP.MKTP.CD" or
                "NY.GDP.PCAP.CD" =>
                [
                    "Current USD values are affected by inflation " +
                    "and exchange-rate movements.",

                    "Nominal GDP growth does not represent " +
                    "real economic growth."
                ],

            "NY.GDP.MKTP.KD" or
                "NY.GDP.PCAP.KD" =>
                [
                    "Constant-price indicators reduce the " +
                    "effect of price changes.",

                    "Historical observations may be revised."
                ],

            "NE.EXP.GNFS.CD" or
                "NE.IMP.GNFS.CD" =>
                [
                    "Current USD trade values are affected " +
                    "by prices and exchange-rate movements."
                ],

            _ =>
            [
                "Results depend on source data quality " +
                "and completeness."
            ]
        };
    }
}