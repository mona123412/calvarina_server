using System.Text.Json.Serialization;

namespace Calvarina.Contracts.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<FlagType>))]
public enum FlagType
{
    /// <summary>Ogni squadra ha le sue bandiere; una bandiera rubata non può più essere ripresa.</summary>
    Static,
    /// <summary>Come la statica, ma le bandiere si possono rubare all'infinito.</summary>
    Dynamic,
    /// <summary>Bandiere neutre sparse per la mappa: chi le porta in base fa punto.</summary>
    Scattered
}
