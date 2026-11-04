using Calvarina.Contracts.State;

namespace Calvarina.Contracts.Realtime.Messages;

/// <summary>Dati riservati a un solo telefono (codici senza NFC), inviati insieme a ogni snapshot.</summary>
public class PrivateInfoMessage
{
    public int GameId { get; set; }
    /// <summary>Statica senza NFC: le bandiere di questo telefono, da far "rubare" agli avversari.</summary>
    public List<SecretCodeDto> FlagCodes { get; set; } = new();
    /// <summary>Bomba senza NFC: codice di innesco (solo ai telefoni attaccanti).</summary>
    public string? BombArmCode { get; set; }
}
