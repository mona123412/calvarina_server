namespace Calvarina.Contracts.State;

public class DominationStateDto
{
    public int? HolderTeamId { get; set; }
    /// <summary>Da quando (ms server) la squadra attuale tiene il punto.</summary>
    public double? HeldSinceMs { get; set; }
    /// <summary>Quando (ms server) il punto tornerà libero se nessuno lo riconferma (null = mai o non visibile).</summary>
    public double? DecayAtMs { get; set; }
    /// <summary>Punti per squadra. Sui telefoni mancano le squadre di cui non si possono vedere i punti.</summary>
    public Dictionary<int, double> Scores { get; set; } = new();
}
