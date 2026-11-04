namespace Calvarina.Domain.Engine;

/// <summary>Dati riservati della partita in corso, visibili solo agli admin (codici senza NFC).</summary>
public sealed class GameSecrets
{
    public List<SecretCode> FlagCodes { get; } = new();
    public string? BombArmCode { get; set; }
}
