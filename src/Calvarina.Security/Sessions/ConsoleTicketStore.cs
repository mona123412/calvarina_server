using System.Collections.Concurrent;
using Calvarina.Security.Tokens;

namespace Calvarina.Security.Sessions;

/// <summary>
/// Biglietti per la pagina game: vengono emessi solo a chi arriva da lobby/dashboard
/// autorizzate e valgono solo per la partita (GameId) per cui sono stati emessi.
/// </summary>
public sealed class ConsoleTicketStore
{
    private readonly ConcurrentDictionary<string, ConsoleTicket> _tickets = new();

    public string Issue(int gameId, string origin)
    {
        var token = SecureTokens.Create();
        _tickets[SecureTokens.Fingerprint(token)] = new ConsoleTicket(gameId, origin);
        return token;
    }

    public ConsoleTicket? Validate(string? token, int currentGameId)
    {
        if (string.IsNullOrEmpty(token)) return null;
        return _tickets.TryGetValue(SecureTokens.Fingerprint(token), out var ticket) && ticket.GameId == currentGameId
            ? ticket
            : null;
    }

    /// <summary>Elimina i biglietti delle partite precedenti.</summary>
    public void PurgeExcept(int currentGameId)
    {
        foreach (var (key, ticket) in _tickets)
            if (ticket.GameId != currentGameId) _tickets.TryRemove(key, out _);
    }
}
