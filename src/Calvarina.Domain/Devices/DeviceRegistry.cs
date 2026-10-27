using System.Security.Cryptography;

namespace Calvarina.Domain.Devices;

/// <summary>Elenco dei telefoni nel server. Non è thread-safe: lo protegge il <c>GameEngine</c>.</summary>
public sealed class DeviceRegistry
{
    private readonly Dictionary<int, Device> _devices = new();
    private int _nextId = 1;

    public IReadOnlyCollection<Device> All => _devices.Values;
    public IEnumerable<Device> Connected => _devices.Values.Where(d => d.Connected);

    public Device? Get(int id) => _devices.GetValueOrDefault(id);

    public Device? FindByResumeToken(string? token) =>
        string.IsNullOrEmpty(token) ? null : _devices.Values.FirstOrDefault(d => d.ResumeToken == token);

    public Device? FindByName(string name, int? exceptId = null) =>
        _devices.Values.FirstOrDefault(d => d.Id != exceptId && string.Equals(d.Name, name, StringComparison.OrdinalIgnoreCase));

    public bool IsNameTaken(string name, int? exceptId = null) => FindByName(name, exceptId) != null;

    public Device Add(string name, int teamId)
    {
        var device = new Device
        {
            Id = _nextId++,
            Name = name,
            TeamId = teamId,
            ResumeToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(16))
        };
        _devices[device.Id] = device;
        return device;
    }

    public bool Remove(int id) => _devices.Remove(id);

    public void UnreadyAll()
    {
        foreach (var d in _devices.Values) d.Ready = false;
    }
}
