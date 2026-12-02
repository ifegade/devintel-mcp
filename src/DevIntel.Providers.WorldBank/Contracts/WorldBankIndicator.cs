namespace DevIntel.Providers.WorldBank.Contracts;

internal sealed class WorldBankIndicator
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Unit { get; init; } = string.Empty;

    public WorldBankReference? Source { get; init; }

    public string SourceNote { get; init; } = string.Empty;

    public string SourceOrganization { get; init; } =
        string.Empty;
}