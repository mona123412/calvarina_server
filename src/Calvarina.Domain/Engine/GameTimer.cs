namespace Calvarina.Domain.Engine;

/// <summary>
/// Cronometro della partita: tiene conto del tempo già giocato nei round precedenti
/// (la sparsa "con stop" riparte da dove era rimasta) e può essere sospeso (bomba innescata).
/// </summary>
public sealed class GameTimer
{
    private double _elapsedBeforeMs;
    private double? _runningSinceMs;

    public double DurationMs { get; private set; }
    public bool Running => _runningSinceMs.HasValue;
    /// <summary>Sospeso: il tempo di gioco non conta più (es. bomba innescata: decide la bomba).</summary>
    public bool Suspended { get; private set; }

    public void Reset(double durationMs)
    {
        DurationMs = durationMs;
        _elapsedBeforeMs = 0;
        _runningSinceMs = null;
        Suspended = false;
    }

    public void Resume(double atMs) => _runningSinceMs ??= atMs;

    public void Pause(double nowMs)
    {
        if (_runningSinceMs is not { } since) return;
        _elapsedBeforeMs += Math.Max(0, nowMs - since);
        _runningSinceMs = null;
    }

    public void Suspend() => Suspended = true;

    public double ElapsedMs(double nowMs) =>
        _elapsedBeforeMs + (_runningSinceMs is { } since ? Math.Max(0, nowMs - since) : 0);

    public double RemainingMs(double nowMs) => Math.Max(0, DurationMs - ElapsedMs(nowMs));

    /// <summary>Istante (ms server) in cui scade il tempo, se il cronometro sta scorrendo.</summary>
    public double? EndAtMs => _runningSinceMs is { } since && !Suspended
        ? since + (DurationMs - _elapsedBeforeMs)
        : null;
}
