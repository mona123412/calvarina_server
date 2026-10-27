namespace Calvarina.Domain.Modes.Domination;

/// <summary>
/// Esponenziale: punti = secondi_continui * 2^x, dove x parte da 0 e aumenta di 1
/// ogni <c>stepSeconds</c> secondi di possesso continuo. Perdere il punto azzera la striscia.
/// </summary>
public sealed class ExponentialDominationScorer : IDominationScorer
{
    private const int MaxExponent = 40;
    private readonly double _stepSeconds;

    public ExponentialDominationScorer(int stepSeconds) => _stepSeconds = Math.Max(1, stepSeconds);

    public double StreakPoints(double seconds)
    {
        if (seconds <= 0) return 0;
        int x = Math.Min(MaxExponent, (int)Math.Floor(seconds / _stepSeconds));
        return seconds * Math.Pow(2, x);
    }
}
