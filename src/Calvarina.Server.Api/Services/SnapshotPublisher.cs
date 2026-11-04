using Calvarina.Contracts.Enums;
using Calvarina.Contracts.Realtime;
using Calvarina.Contracts.State;
using Calvarina.Domain.Engine;
using Calvarina.Realtime;

namespace Calvarina.Server.Api.Services;

/// <summary>
/// Invia lo snapshot a tutti i client quando lo stato cambia. Più cambiamenti ravvicinati
/// vengono raggruppati in un solo invio (25 ms) per non intasare la rete.
/// Le pagine web ricevono lo snapshot completo; ogni telefono riceve solo ciò che la sua squadra
/// può vedere, seguito dai suoi dati riservati (es. il codice della sua bandiera).
/// </summary>
public sealed class SnapshotPublisher
{
    private static readonly TimeSpan Coalesce = TimeSpan.FromMilliseconds(25);

    private readonly GameEngine _engine;
    private readonly ConnectionRegistry _registry;
    private int _scheduled;

    public SnapshotPublisher(GameEngine engine, ConnectionRegistry registry)
    {
        _engine = engine;
        _registry = registry;
    }

    public void Attach() => _engine.StateChanged += Schedule;

    public void Schedule()
    {
        if (Interlocked.Exchange(ref _scheduled, 1) == 1) return;
        _ = Task.Run(async () =>
        {
            await Task.Delay(Coalesce);
            Interlocked.Exchange(ref _scheduled, 0);
            var snapshot = _engine.GetSnapshot();
            string? fullJson = null;
            foreach (var connection in _registry.All.Where(c => c.Role != null))
            {
                if (IsJoinedDevice(connection, out _))
                {
                    SendTo(connection, snapshot);
                    continue;
                }
                fullJson ??= RealtimeJson.Serialize(MessageTypes.Snapshot, snapshot);
                var payload = fullJson;
                connection.SendLazy(() => payload);
            }
        });
    }

    public void SendTo(RealtimeConnection connection) => SendTo(connection, _engine.GetSnapshot());

    private void SendTo(RealtimeConnection connection, GameSnapshotDto snapshot)
    {
        if (!IsJoinedDevice(connection, out var deviceId))
        {
            connection.Send(MessageTypes.Snapshot, snapshot);
            return;
        }
        connection.Send(MessageTypes.Snapshot, SnapshotVisibility.ForDevice(snapshot, deviceId));
        connection.Send(MessageTypes.PrivateInfo, _engine.GetPrivateInfo(deviceId));
    }

    private static bool IsJoinedDevice(RealtimeConnection connection, out int deviceId)
    {
        deviceId = connection.DeviceId ?? 0;
        return connection.Role == ClientRole.Device && connection.DeviceId.HasValue;
    }
}
