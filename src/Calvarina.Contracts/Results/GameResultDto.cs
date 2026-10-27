using Calvarina.Contracts.Enums;

namespace Calvarina.Contracts.Results;

public class GameResultDto
{
    public int GameId { get; set; }
    public GameMode Mode { get; set; }
    public GameEndReason Reason { get; set; }
    /// <summary>False per gli stop di emergenza: risultati non conteggiati nelle statistiche.</summary>
    public bool Valid { get; set; }
    public List<int> WinnerTeamIds { get; set; } = new();
    /// <summary>Etichetta del punteggio (es. "Morti", "Bandiere", "Punti").</summary>
    public string ScoreLabel { get; set; } = "";
    /// <summary>True se vince chi ha il punteggio più basso (deathmatch).</summary>
    public bool LowerIsBetter { get; set; }
    public double DurationSeconds { get; set; }
    public List<TeamResultDto> Teams { get; set; } = new();
    public List<DeviceResultDto> Devices { get; set; } = new();
    public string Summary { get; set; } = "";
}
