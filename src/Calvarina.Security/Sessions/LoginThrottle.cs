using System.Collections.Concurrent;

namespace Calvarina.Security.Sessions;

/// <summary>
/// Contro i tentativi a raffica: dopo 5 password sbagliate dallo stesso indirizzo si attende,
/// con un'attesa che raddoppia a ogni ulteriore errore (max 15 minuti).
/// </summary>
public sealed class LoginThrottle
{
    private const int FreeAttempts = 5;
    private static readonly TimeSpan MaxLockout = TimeSpan.FromMinutes(15);
    private readonly ConcurrentDictionary<string, (int Failures, DateTime LockedUntil)> _state = new();

    public TimeSpan? RetryAfter(string client)
    {
        if (!_state.TryGetValue(client, out var s)) return null;
        var wait = s.LockedUntil - DateTime.UtcNow;
        return wait > TimeSpan.Zero ? wait : null;
    }

    public void RegisterFailure(string client)
    {
        _state.AddOrUpdate(client,
            _ => (1, DateTime.MinValue),
            (_, s) =>
            {
                int failures = s.Failures + 1;
                if (failures < FreeAttempts) return (failures, DateTime.MinValue);
                var seconds = Math.Min(MaxLockout.TotalSeconds, 30 * Math.Pow(2, failures - FreeAttempts));
                return (failures, DateTime.UtcNow.AddSeconds(seconds));
            });
    }

    public void RegisterSuccess(string client) => _state.TryRemove(client, out _);
}
