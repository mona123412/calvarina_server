using System.Text.Json.Serialization;

namespace Calvarina.Contracts.Enums;

/// <summary>Esito di una scansione (carta NFC o codice) inviata al server.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ScanOutcome>))]
public enum ScanOutcome
{
    Accepted,
    NotRegistered,
    NotAFlag,
    AlreadyOwned,
    AlreadyCaptured,
    WrongTeam,
    InvalidCode,
    NotAllowedNow
}
