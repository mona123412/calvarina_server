using Calvarina.Contracts.Enums;

namespace Calvarina.Contracts.Settings;

public class CaptureFlagSettingsDto
{
    /// <summary>
    /// True = bandiere su carte NFC registrate. False = codici numerici casuali: nella statica ogni
    /// telefono mostra il codice della propria bandiera, nella sparsa ogni pagina game aperta ne mostra uno.
    /// </summary>
    public bool UseNfc { get; set; } = true;
    public FlagType FlagType { get; set; } = FlagType.Static;
    /// <summary>Sparsa: ferma la partita (si torna al pre-game) a ogni cattura.</summary>
    public bool StopOnCapture { get; set; }
    /// <summary>Sparsa + stop: alla ripartenza le bandiere già prese tornano disponibili.</summary>
    public bool ResetFlagsOnStop { get; set; }
    /// <summary>Statica / sparsa senza stop: termina quando non ci sono più bandiere da prendere.</summary>
    public bool EndWhenAllCaptured { get; set; }
    /// <summary>Senza NFC: cifre dei codici generati (3 o 4).</summary>
    public int CodeDigits { get; set; } = 4;
    /// <summary>Chi vede punteggi e stato delle bandiere sui telefoni.</summary>
    public TeamVisibilityDto FlagsVisibility { get; set; } = new();
}
