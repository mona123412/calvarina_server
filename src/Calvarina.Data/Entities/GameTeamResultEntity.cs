namespace Calvarina.Data.Entities;

public class GameTeamResultEntity
{
    public int Id { get; set; }
    public int GameRecordId { get; set; }
    public string TeamName { get; set; } = "";
    public string Color { get; set; } = "";
    public double Score { get; set; }
    public bool Winner { get; set; }
    public int Deaths { get; set; }
    public int Captures { get; set; }
    public int Players { get; set; }
}
