using System.Text.Json.Serialization;

namespace Calvarina.Contracts.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<BombStatus>))]
public enum BombStatus
{
    Idle,
    Armed,
    Defused,
    Exploded
}
