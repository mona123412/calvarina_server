using Calvarina.Contracts.Realtime;
using Calvarina.Domain.Engine;
using Calvarina.Realtime;

namespace Calvarina.Server.Api.Services;

/// <summary>
/// Invia lo snapshot a tutti i client quando lo stato cambia. Più cambiamenti ravvicinati
/// vengono raggruppati in un solo invio (25 ms) per non intasare la rete.
/// </summary>
public sealed class SnapshotPublisher
{
    private static readonly TimeSpan Coalesce = TimeSpan.FromMilliseconds(25);
    private readonly GameEngine _engine;
    private readonly RealtimeBroadcaster _broadcaster;
    private int _scheduled;

    public SnapshotPublisher(GameEngine engine, RealtimeBroadcaster broadcaster)
    {
        _engine = engine;
        _broadcaster = broadcaster;
    }

    public void Attach() => _engine.StateChanged += Schedule;

    public void Schedule()
    {
        if (Interlocked.Exchange(ref _scheduled, 1) == 1) return;
        _ = Task.Run(async () =>
        {
            await Task.Delay(Coalesce);
            Interlocked.Exchange(ref _scheduled, 0);
            _broadcaster.ToAll(MessageTypes.Snapshot, _engine.GetSnapshot());
        });
    }

    public void SendTo(RealtimeConnection connection) =>
        connection.Send(MessageTypes.Snapshot, _engine.GetSnapshot());
}
