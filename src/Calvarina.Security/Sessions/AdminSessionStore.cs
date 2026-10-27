using System.Collections.Concurrent;
using Calvarina.Security.Tokens;

namespace Calvarina.Security.Sessions;

/// <summary>
/// Sessioni admin in memoria ("la bolla" dashboard/impostazioni). Scadenza scorrevole:
/// ogni uso la rinnova. In memoria si salva solo l'impronta del gettone.
/// </summary>
public sealed class AdminSessionStore
{
    private static readonly TimeSpan IdleTimeout = TimeSpan.FromHours(6);
    private readonly ConcurrentDictionary<string, DateTime> _sessions = new();

    public string Create()
    {
        var token = SecureTokens.Create();
        _sessions[SecureTokens.Fingerprint(token)] = DateTime.UtcNow.Add(IdleTimeout);
        return token;
    }

    public bool Validate(string? token)
    {
        if (string.IsNullOrEmpty(token)) return false;
        var key = SecureTokens.Fingerprint(token);
        if (!_sessions.TryGetValue(key, out var expires)) return false;
        if (expires < DateTime.UtcNow)
        {
            _sessions.TryRemove(key, out _);
            return false;
        }
        _sessions[key] = DateTime.UtcNow.Add(IdleTimeout);
        return true;
    }

    public void Revoke(string? token)
    {
        if (!string.IsNullOrEmpty(token)) _sessions.TryRemove(SecureTokens.Fingerprint(token), out _);
    }

    /// <summary>Chiude tutte le sessioni (es. dopo un cambio password).</summary>
    public void RevokeAll() => _sessions.Clear();
}
