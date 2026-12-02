namespace DevIntel.Providers.WorldBank.Contracts;

internal sealed class WorldBankCountry
{
    public string Id { get; init; } = string.Empty;

    public string Iso2Code { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public WorldBankReference? Region { get; init; }

    public WorldBankReference? IncomeLevel { get; init; }

    public string CapitalCity { get; init; } = string.Empty;
}