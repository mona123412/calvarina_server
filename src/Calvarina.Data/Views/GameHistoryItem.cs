namespace Calvarina.Data.Views;

public sealed class GameHistoryItem
{
    public int Id { get; set; }
    public DateTime EndedAtUtc { get; set; }
    public string Mode { get; set; } = "";
    public string Reason { get; set; } = "";
    public bool Valid { get; set; }
    public double DurationSeconds { get; set; }
    public int PlayerCount { get; set; }
    public string Summary { get; set; } = "";
}
