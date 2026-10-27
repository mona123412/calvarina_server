namespace Calvarina.Domain.Modes.Domination;

/// <summary>Lineare: un punto per secondo.</summary>
public sealed class LinearDominationScorer : IDominationScorer
{
    public double StreakPoints(double seconds) => Math.Max(0, seconds);
}
