namespace Calvarina.Contracts.Lobby;

/// <summary>Carta NFC accettata dal server.</summary>
public class CardDto
{
    /// <summary>Identificativo letto dalla carta (UID esadecimale o testo NDEF), maiuscolo.</summary>
    public string Uid { get; set; } = "";
    public string Label { get; set; } = "";
    /// <summary>Squadra di appartenenza (null = neutra).</summary>
    public int? TeamId { get; set; }
}
