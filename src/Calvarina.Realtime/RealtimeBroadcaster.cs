using Calvarina.Contracts.Enums;
using Calvarina.Contracts.Realtime;

namespace Calvarina.Realtime;

/// <summary>Invio a gruppi di connessioni. Il JSON viene serializzato una volta sola.</summary>
public sealed class RealtimeBroadcaster
{
    private readonly ConnectionRegistry _registry;

    public RealtimeBroadcaster(ConnectionRegistry registry) => _registry = registry;

    public void ToAll(string type, object? data) => Send(_registry.All.Where(c => c.Role != null), type, data);

    public void ToRole(ClientRole role, string type, object? data) => Send(_registry.WithRole(role), type, data);

    /// <summary>A tutti i telefoni entrati nel server.</summary>
    public void ToJoinedDevices(string type, object? data) =>
        Send(_registry.WithRole(ClientRole.Device).Where(c => c.DeviceId != null), type, data);

    public void ToDevice(int deviceId, string type, object? data) => Send(_registry.ForDevice(deviceId), type, data);

    private static void Send(IEnumerable<RealtimeConnection> targets, string type, object? data)
    {
        string? json = null;
        foreach (var c in targets)
        {
            json ??= RealtimeJson.Serialize(type, data);
            var payload = json;
            c.SendLazy(() => payload);
        }
    }
}
