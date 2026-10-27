using Calvarina.Contracts.Enums;

namespace Calvarina.Contracts.State;

public class BombStateDto
{
    public BombStatus Status { get; set; }
    public int AttackerTeamId { get; set; }
    public int? ArmedByTeamId { get; set; }
    public double? ExplodeAtMs { get; set; }
    public bool ShowTimerOnDevices { get; set; }
    /// <summary>Disinnesco a pressione: da quando il tasto è premuto (null = non premuto).</summary>
    public double? DefuseHoldSinceMs { get; set; }
}
