using System.Collections.Frozen;
using DevIntel.Semantics.Abstractions;
using DevIntel.Semantics.Models;

namespace DevIntel.Semantics.Registries;

public sealed class IndicatorSemanticsRegistry
    : IIndicatorSemanticsRegistry
{
    private readonly FrozenDictionary<
        IndicatorIdentity,
        IndicatorSemantics> _registry;

    private readonly IReadOnlyCollection<
        IndicatorSemantics> _definitions;

    public string Version { get; }

    public IndicatorSemanticsRegistry(
        IEnumerable<IndicatorSemantics> definitions,
        string version)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        ArgumentException.ThrowIfNullOrWhiteSpace(version);

        Version = version.Trim();

        var entries = new Dictionary<
            IndicatorIdentity,
            IndicatorSemantics>();

        foreach (var definition in definitions)
        {
            ArgumentNullException.ThrowIfNull(definition);

            if (!entries.TryAdd(
                definition.Identity,
                definition))
            {
                throw new InvalidOperationException(
                    $"Duplicate indicator semantics: " +
                    $"{definition.Identity}");
            }
        }

        _registry = entries.ToFrozenDictionary();

        _definitions = Array.AsReadOnly(
            entries.Values
                .OrderBy(
                    item => item.Identity.Provider,
                    StringComparer.Ordinal)
                .ThenBy(
                    item => item.Identity.SourceId,
                    StringComparer.Ordinal)
                .ThenBy(
                    item => item.Identity.IndicatorCode,
                    StringComparer.Ordinal)
                .ToArray());
    }

    public IndicatorSemantics? Get(
        IndicatorIdentity identity)
    {
        ArgumentNullException.ThrowIfNull(identity);

        return _registry.GetValueOrDefault(identity);
    }

    public bool TryGet(
        IndicatorIdentity identity,
        out IndicatorSemantics? semantics)
    {
        ArgumentNullException.ThrowIfNull(identity);

        return _registry.TryGetValue(
            identity,
            out semantics);
    }

    public IReadOnlyCollection<IndicatorSemantics> GetAll()
    {
        return _definitions;
    }

    public bool Supports(
        IndicatorIdentity identity,
        AnalyticalOperation operation)
    {
        return Get(identity)?.Supports(operation) ?? false;
    }
}