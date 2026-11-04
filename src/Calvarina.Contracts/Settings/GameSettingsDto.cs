using Calvarina.Contracts.Enums;

namespace Calvarina.Contracts.Settings;

/// <summary>Configurazione completa della prossima partita, scelta dalla dashboard.</summary>
public class GameSettingsDto
{
    public GameMode Mode { get; set; } = GameMode.Deathmatch;
    public int DurationMinutes { get; set; } = 15;
    /// <summary>Secondi di conto alla rovescia quando tutti sono pronti (5-10).</summary>
    public int CountdownSeconds { get; set; } = 10;
    public DeathmatchSettingsDto Deathmatch { get; set; } = new();
    public CaptureFlagSettingsDto CaptureFlag { get; set; } = new();
    public DominationSettingsDto Domination { get; set; } = new();
    public BombSettingsDto Bomb { get; set; } = new();
    public PageAccessSettingsDto PageAccess { get; set; } = new();
}
