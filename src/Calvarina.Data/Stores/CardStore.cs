using Calvarina.Contracts.Lobby;
using Calvarina.Data.Entities;
using Calvarina.Domain.Cards;
using Microsoft.EntityFrameworkCore;

namespace Calvarina.Data.Stores;

public sealed class CardStore
{
    private readonly IDbContextFactory<CalvarinaDbContext> _factory;

    public CardStore(IDbContextFactory<CalvarinaDbContext> factory) => _factory = factory;

    public async Task<List<RegisteredCard>> GetAllAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Cards.OrderBy(c => c.AddedAtUtc)
            .Select(c => new RegisteredCard(c.Uid, c.Label, c.TeamId)).ToListAsync();
    }

    /// <summary>Aggiunge o aggiorna una carta. Ritorna true se era nuova.</summary>
    public async Task<bool> UpsertAsync(string uid, string label, int? teamId)
    {
        uid = CardIds.Normalize(uid);
        await using var db = await _factory.CreateDbContextAsync();
        var entity = await db.Cards.FindAsync(uid);
        bool isNew = entity == null;
        if (entity == null)
        {
            entity = new CardEntity { Uid = uid, AddedAtUtc = DateTime.UtcNow };
            db.Cards.Add(entity);
        }
        entity.Label = label.Trim();
        entity.TeamId = teamId;
        await db.SaveChangesAsync();
        return isNew;
    }

    /// <summary>Aggiunge solo le carte non ancora presenti. Ritorna quante ne ha aggiunte.</summary>
    public async Task<int> AddMissingAsync(IEnumerable<CardDto> cards)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var existing = (await db.Cards.Select(c => c.Uid).ToListAsync()).ToHashSet();
        int added = 0;
        foreach (var c in cards)
        {
            var uid = CardIds.Normalize(c.Uid);
            if (uid.Length == 0 || !existing.Add(uid)) continue;
            db.Cards.Add(new CardEntity { Uid = uid, Label = (c.Label ?? "").Trim(), TeamId = null, AddedAtUtc = DateTime.UtcNow });
            added++;
        }
        await db.SaveChangesAsync();
        return added;
    }

    public async Task<bool> DeleteAsync(string uid)
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Cards.Where(c => c.Uid == CardIds.Normalize(uid)).ExecuteDeleteAsync() > 0;
    }

    public async Task ClearAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        await db.Cards.ExecuteDeleteAsync();
    }
}
