using Calvarina.Domain.Time;
using Calvarina.Realtime;

namespace Calvarina.Server.Api.Hosting;

/// <summary>Un solo orologio per motore di gioco e sincronizzazione dei client.</summary>
public sealed class ServerClock : IGameClock, IRealtimeClock
{
    private readonly MonotonicGameClock _inner = new();

    public double NowMs => _inner.NowMs;
}
