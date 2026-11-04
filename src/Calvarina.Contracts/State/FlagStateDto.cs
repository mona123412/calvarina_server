namespace Calvarina.Contracts.State;

public class FlagStateDto
{
    /// <summary>Bandiere in gioco (sui telefoni solo quelle delle squadre visibili e quelle neutre).</summary>
    public List<FlagStatusDto> Flags { get; set; } = new();
    /// <summary>Punteggio (bandiere) per squadra. Sui telefoni mancano le squadre non visibili.</summary>
    public Dictionary<int, int> Scores { get; set; } = new();
}
