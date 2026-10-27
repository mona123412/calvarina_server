namespace Calvarina.Contracts.State;

public class DominationStateDto
{
    public int? HolderTeamId { get; set; }
    /// <summary>Da quando (ms server) la squadra attuale tiene il punto.</summary>
    public double? HeldSinceMs { get; set; }
    public Dictionary<int, double> Scores { get; set; } = new();
}
