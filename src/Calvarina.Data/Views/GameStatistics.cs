namespace Calvarina.Data.Views;

public sealed class GameStatistics
{
    public int TotalGames { get; set; }
    public int ValidGames { get; set; }
    public int InterruptedGames { get; set; }
    public double AverageDurationMinutes { get; set; }
    public double AveragePlayers { get; set; }
    public List<LabelValue> GamesByMode { get; set; } = new();
    public List<LabelValue> GamesPerDay { get; set; } = new();
    public List<LabelValue> AverageDurationByMode { get; set; } = new();
    public List<TeamStatistic> WinsByTeam { get; set; } = new();
}
