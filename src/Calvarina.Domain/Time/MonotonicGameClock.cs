using System.Diagnostics;

namespace Calvarina.Domain.Time;

/// <summary>Orologio basato su <see cref="Stopwatch"/>: risoluzione sub-millisecondo e nessun salto.</summary>
public sealed class MonotonicGameClock : IGameClock
{
    private static readonly double TicksToMs = 1000.0 / Stopwatch.Frequency;
    private readonly long _origin = Stopwatch.GetTimestamp();

    public double NowMs => (Stopwatch.GetTimestamp() - _origin) * TicksToMs;
}
