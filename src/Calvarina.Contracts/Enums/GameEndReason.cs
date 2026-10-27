using System.Text.Json.Serialization;

namespace Calvarina.Contracts.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<GameEndReason>))]
public enum GameEndReason
{
    TimeUp,
    AdminEnded,
    EmergencyStop,
    AllFlagsCaptured,
    BombArmed,
    BombExploded,
    BombDefused
}
