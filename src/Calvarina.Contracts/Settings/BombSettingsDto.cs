using Calvarina.Contracts.Enums;

namespace Calvarina.Contracts.Settings;

public class BombSettingsDto
{
    /// <summary>True = la bomba si innesca con una carta NFC registrata; false = con un codice generato.</summary>
    public bool UseNfc { get; set; } = true;
    /// <summary>Squadra che deve innescare la bomba (obbligatoria per avviare la partita).</summary>
    public int AttackerTeamId { get; set; }
    /// <summary>True = appena innescata la partita finisce (vincono gli attaccanti).</summary>
    public bool EndOnArm { get; set; }
    /// <summary>Secondi dall'innesco all'esplosione.</summary>
    public int FuseSeconds { get; set; } = 120;
    /// <summary>Mostra sui telefoni il tempo che manca all'esplosione.</summary>
    public bool ShowTimerOnDevices { get; set; } = true;

    public BombDefuseMethod DefuseMethod { get; set; } = BombDefuseMethod.HoldButton;
    /// <summary>Tasto "disinnesca": secondi da tenere premuto.</summary>
    public int HoldSeconds { get; set; } = 10;
    /// <summary>Minigiochi: difficoltà (es. quanti simboli da ricordare).</summary>
    public int MinigameLevel { get; set; } = 6;

    /// <summary>Minigioco personalizzato: parte grafica (HTML).</summary>
    public string CustomHtml { get; set; } = "";
    /// <summary>Minigioco personalizzato: logica (JavaScript).</summary>
    public string CustomScript { get; set; } = "";
}
