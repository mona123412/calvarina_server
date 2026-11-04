using System.Text.Json.Serialization;

namespace Calvarina.Contracts.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<BombDefuseMethod>))]
public enum BombDefuseMethod
{
    HoldButton,
    MemoryNumbers,
    MemoryLetters,
    MemoryMixed,
    Math,
    ConnectDots,
    Custom
}
