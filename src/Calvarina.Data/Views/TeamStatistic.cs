namespace Calvarina.Data.Views;

public sealed class TeamStatistic
{
    public string TeamName { get; set; } = "";
    public string Color { get; set; } = "";
    public int Games { get; set; }
    public int Wins { get; set; }
    public double AverageScore { get; set; }
    public int TotalDeaths { get; set; }
    public int TotalCaptures { get; set; }
}
