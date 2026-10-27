namespace Calvarina.Contracts.State;

public class FlagStateDto
{
    public List<FlagStatusDto> Flags { get; set; } = new();
    /// <summary>Punteggio (bandiere) per squadra.</summary>
    public Dictionary<int, int> Scores { get; set; } = new();
}
