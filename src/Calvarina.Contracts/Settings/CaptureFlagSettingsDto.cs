using Calvarina.Contracts.Enums;

namespace Calvarina.Contracts.Settings;

public class CaptureFlagSettingsDto
{
    /// <summary>True = bandiere su carte NFC registrate; false = codici numerici generati a caso.</summary>
    public bool UseNfc { get; set; } = true;
    public FlagType FlagType { get; set; } = FlagType.Static;

    /// <summary>Sparsa: ferma la partita (si torna al pre-game) a ogni cattura.</summary>
    public bool StopOnCapture { get; set; }
    /// <summary>Sparsa + stop: alla ripartenza le bandiere già prese tornano disponibili.</summary>
    public bool ResetFlagsOnStop { get; set; }
    /// <summary>Statica / sparsa senza stop: termina quando non ci sono più bandiere da prendere.</summary>
    public bool EndWhenAllCaptured { get; set; }

    /// <summary>Senza NFC, modalità sparsa: quante bandiere (codici) generare.</summary>
    public int CodeFlagCount { get; set; } = 3;
    /// <summary>Senza NFC: cifre dei codici generati (3 o 4).</summary>
    public int CodeDigits { get; set; } = 4;
}
