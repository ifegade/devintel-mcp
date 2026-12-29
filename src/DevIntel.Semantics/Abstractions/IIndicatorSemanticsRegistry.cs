using DevIntel.Semantics.Models;

namespace DevIntel.Semantics.Abstractions;

public interface IIndicatorSemanticsRegistry
{
    string Version { get; }

    IndicatorSemantics? Get(
        IndicatorIdentity identity);

    bool TryGet(
        IndicatorIdentity identity,
        out IndicatorSemantics? semantics);

    IReadOnlyCollection<IndicatorSemantics> GetAll();

    bool Supports(
        IndicatorIdentity identity,
        AnalyticalOperation operation);
}