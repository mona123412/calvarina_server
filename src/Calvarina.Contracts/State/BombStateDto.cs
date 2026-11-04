using Calvarina.Contracts.Enums;

namespace Calvarina.Contracts.State;

public class BombStateDto
{
    public BombStatus Status { get; set; }
    public int AttackerTeamId { get; set; }
    public int? ArmedByTeamId { get; set; }
    /// <summary>Istante dell'esplosione (sui telefoni null se il tempo non è visibile a quello schieramento).</summary>
    public double? ExplodeAtMs { get; set; }
    /// <summary>Prova a tasto (innesco o disinnesco): da quando è premuto (null = non premuto).</summary>
    public double? HoldSinceMs { get; set; }
}
