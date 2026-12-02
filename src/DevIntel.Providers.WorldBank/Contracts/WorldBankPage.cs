namespace DevIntel.Providers.WorldBank.Contracts;

internal sealed record WorldBankPage<T>(
    WorldBankMetadata Metadata,
    IReadOnlyList<T> Data
);