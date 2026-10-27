namespace Calvarina.Data.Entities;

/// <summary>Partita conclusa salvata nello storico.</summary>
public class GameRecordEntity
{
    public int Id { get; set; }
    public DateTime EndedAtUtc { get; set; }
    public string Mode { get; set; } = "";
    public string Reason { get; set; } = "";
    public bool Valid { get; set; }
    public double DurationSeconds { get; set; }
    public int PlayerCount { get; set; }
    public string Summary { get; set; } = "";
    /// <summary>Risultato completo in JSON (per rivederlo identico).</summary>
    public string ResultJson { get; set; } = "";
    public List<GameTeamResultEntity> Teams { get; set; } = new();
}
