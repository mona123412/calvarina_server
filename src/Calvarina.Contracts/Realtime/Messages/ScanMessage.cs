namespace Calvarina.Contracts.Realtime.Messages;

/// <summary>Scansione inviata dal telefono: carta NFC (Uid) oppure codice digitato a mano (Code).</summary>
public class ScanMessage
{
    public string? Uid { get; set; }
    public string? Code { get; set; }
}
