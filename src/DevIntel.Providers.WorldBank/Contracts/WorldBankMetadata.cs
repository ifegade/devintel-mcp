using System.Text.Json.Serialization;

namespace DevIntel.Providers.WorldBank.Contracts;

internal sealed class WorldBankMetadata
{
    public int Page { get; init; }

    public int Pages { get; init; }

    [JsonPropertyName("per_page")]
    public int PerPage { get; init; }

    public int Total { get; init; }

    [JsonPropertyName("sourceid")]
    public string? SourceId { get; init; }

    [JsonPropertyName("lastupdated")]
    public string? LastUpdated { get; init; }
}