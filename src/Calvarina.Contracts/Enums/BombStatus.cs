using System.Text.Json.Serialization;

namespace Calvarina.Contracts.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<BombStatus>))]
public enum BombStatus
{
    Idle,
    /// <summary>Carta o codice accettati: gli attaccanti stanno superando la prova di innesco.</summary>
    Arming,
    Armed,
    Defused,
    Exploded
}
