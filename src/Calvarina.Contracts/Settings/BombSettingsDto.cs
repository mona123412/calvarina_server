using Calvarina.Contracts.Enums;

namespace Calvarina.Contracts.Settings;

public class BombSettingsDto
{
    /// <summary>
    /// True = la bomba si innesca con una carta NFC registrata; false = con un codice generato,
    /// che compare sui telefoni della squadra attaccante e si inserisce nella pagina game.
    /// </summary>
    public bool UseNfc { get; set; } = true;
    /// <summary>Squadra che deve innescare la bomba (obbligatoria per avviare la partita).</summary>
    public int AttackerTeamId { get; set; }
    /// <summary>Prova da superare sulla pagina game dopo carta/codice per completare l'innesco.</summary>
    public BombChallengeDto Arm { get; set; } = new() { Method = BombChallengeMethod.None };
    /// <summary>True = appena innescata la partita finisce (vincono gli attaccanti).</summary>
    public bool EndOnArm { get; set; }
    /// <summary>Secondi dall'innesco all'esplosione.</summary>
    public int FuseSeconds { get; set; } = 120;
    /// <summary>Prova per disinnescare la bomba sulla pagina game.</summary>
    public BombChallengeDto Defuse { get; set; } = new();
    /// <summary>Chi vede sui telefoni il tempo all'esplosione.</summary>
    public BombSidesVisibilityDto TimerVisibility { get; set; } = new();
    /// <summary>Allarme sui telefoni quando la bomba viene innescata.</summary>
    public bool AlarmOnDevices { get; set; } = true;
    /// <summary>Allarme sulla pagina game quando la bomba viene innescata.</summary>
    public bool AlarmOnConsole { get; set; } = true;
}
