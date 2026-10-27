namespace Calvarina.Domain.Modes.Domination;

/// <summary>Calcola i punti di una "striscia" di possesso continuo lunga <c>seconds</c> secondi.</summary>
public interface IDominationScorer
{
    double StreakPoints(double seconds);
}
