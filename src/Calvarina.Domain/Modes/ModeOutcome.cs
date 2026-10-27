namespace Calvarina.Domain.Modes;

/// <summary>Punteggi finali calcolati da una modalità.</summary>
public sealed class ModeOutcome
{
    public Dictionary<int, double> Scores { get; init; } = new();
    /// <summary>Vincitori decisi dalla modalità; null = vince il punteggio migliore.</summary>
    public List<int>? Winners { get; init; }
    public string ScoreLabel { get; init; } = "Punti";
    public bool LowerIsBetter { get; init; }
    public string Summary { get; init; } = "";
}
