using Calvarina.Contracts.Enums;
using Calvarina.Domain.Engine;
using Microsoft.Extensions.Hosting;

namespace Calvarina.Server.Api.Services;

/// <summary>
/// Battito del motore: ogni 20 ms fa avanzare il tempo (inizio esatto, fine, bomba).
/// Durante la partita invia uno snapshot al secondo, utile per i punteggi del dominio.
/// </summary>
public sealed class GameTickService : BackgroundService
{
    private readonly GameEngine _engine;
    private readonly SnapshotPublisher _publisher;

    public GameTickService(GameEngine engine, SnapshotPublisher publisher)
    {
        _engine = engine;
        _publisher = publisher;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(20));
        long lastPeriodic = Environment.TickCount64;

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            _engine.Tick();

            if (_engine.Phase == GamePhase.InGame && Environment.TickCount64 - lastPeriodic >= 1000)
            {
                lastPeriodic = Environment.TickCount64;
                _publisher.Schedule();
            }
        }
    }
}
