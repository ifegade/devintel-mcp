using System.Text.Json.Serialization;

namespace DevIntel.Providers.WorldBank.Contracts;

internal sealed class WorldBankObservation
{
    public WorldBankReference? Indicator { get; init; }

    public WorldBankReference? Country { get; init; }

    [JsonPropertyName("countryiso3code")]
    public string CountryIso3Code { get; init; } =
        string.Empty;

    public string Date { get; init; } = string.Empty;

    public decimal? Value { get; init; }

    public string Unit { get; init; } = string.Empty;

    [JsonPropertyName("obs_status")]
    public string ObservationStatus { get; init; } =
        string.Empty;
}