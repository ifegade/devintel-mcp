using System.Text.Json.Serialization;

namespace DevIntel.Application.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum MissingObservationReason
{
    NotReturnedByProvider,
    NullValue
}