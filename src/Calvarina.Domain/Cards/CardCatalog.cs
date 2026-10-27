using Calvarina.Contracts.Lobby;

namespace Calvarina.Domain.Cards;

/// <summary>Elenco in memoria delle carte accettate, con un numero di versione che cresce a ogni modifica.</summary>
public sealed class CardCatalog
{
    private readonly Dictionary<string, RegisteredCard> _byUid = new(StringComparer.Ordinal);

    public int Version { get; private set; }
    public IReadOnlyCollection<RegisteredCard> All => _byUid.Values;

    public RegisteredCard? Find(string? uid)
    {
        var key = CardIds.Normalize(uid);
        return key.Length > 0 && _byUid.TryGetValue(key, out var card) ? card : null;
    }

    public void ReplaceAll(IEnumerable<RegisteredCard> cards)
    {
        _byUid.Clear();
        foreach (var c in cards)
        {
            var key = CardIds.Normalize(c.Uid);
            if (key.Length > 0) _byUid[key] = c with { Uid = key };
        }
        Version++;
    }
}
