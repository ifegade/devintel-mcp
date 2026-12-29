namespace DevIntel.Semantics.Models;

public sealed record IndicatorSemantics
{
    public IndicatorIdentity Identity { get; }

    public string IndicatorName { get; }

    public string Description { get; }

    public MeasurementType MeasurementType { get; }

    public string Unit { get; }

    public PriceBasis PriceBasis { get; }

    public ObservationFrequency Frequency { get; }

    public AnalyticalOperation SupportedOperations { get; }

    public IReadOnlyList<string> Limitations { get; }

    public IndicatorSemantics(
        IndicatorIdentity identity,
        string indicatorName,
        string description,
        MeasurementType measurementType,
        string unit,
        PriceBasis priceBasis,
        ObservationFrequency frequency,
        AnalyticalOperation supportedOperations,
        IEnumerable<string> limitations)
    {
        ArgumentNullException.ThrowIfNull(identity);
        ArgumentNullException.ThrowIfNull(limitations);

        ArgumentException.ThrowIfNullOrWhiteSpace(
            indicatorName);

        ArgumentException.ThrowIfNullOrWhiteSpace(
            description);

        ArgumentException.ThrowIfNullOrWhiteSpace(unit);

        Identity = identity;
        IndicatorName = indicatorName.Trim();
        Description = description.Trim();
        MeasurementType = measurementType;
        Unit = unit.Trim();
        PriceBasis = priceBasis;
        Frequency = frequency;
        SupportedOperations = supportedOperations;

        Limitations = Array.AsReadOnly(
            limitations
                .Where(value =>
                    !string.IsNullOrWhiteSpace(value))
                .Select(value => value.Trim())
                .Distinct(StringComparer.Ordinal)
                .ToArray());
    }

    public bool Supports(AnalyticalOperation operation)
    {
        return operation != AnalyticalOperation.None &&
               (SupportedOperations & operation) == operation;
    }
}