using System.Text.Json.Serialization;

namespace Calvarina.Contracts.Enums;

/// <summary>Prova da superare sulla pagina game per innescare o disinnescare la bomba.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<BombChallengeMethod>))]
public enum BombChallengeMethod
{
    /// <summary>Nessuna prova (solo per l'innesco: basta la carta o il codice).</summary>
    None,
    HoldButton,
    MemoryNumbers,
    MemoryLetters,
    MemoryMixed,
    Math,
    ConnectDots,
    Custom
}
