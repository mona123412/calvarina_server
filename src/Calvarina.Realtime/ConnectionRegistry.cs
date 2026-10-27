using System.Collections.Concurrent;
using Calvarina.Contracts.Enums;

namespace Calvarina.Realtime;

public sealed class ConnectionRegistry
{
    private readonly ConcurrentDictionary<string, RealtimeConnection> _connections = new();

    public IEnumerable<RealtimeConnection> All => _connections.Values;

    public void Add(RealtimeConnection c) => _connections[c.Id] = c;
    public void Remove(RealtimeConnection c) => _connections.TryRemove(c.Id, out _);

    public IEnumerable<RealtimeConnection> ForDevice(int deviceId) =>
        _connections.Values.Where(c => c.DeviceId == deviceId);

    public IEnumerable<RealtimeConnection> WithRole(ClientRole role) =>
        _connections.Values.Where(c => c.Role == role);
}
