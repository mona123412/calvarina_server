using Calvarina.Data.Entities;
using Calvarina.Domain.Teams;
using Microsoft.EntityFrameworkCore;

namespace Calvarina.Data.Stores;

public sealed class TeamStore
{
    private readonly IDbContextFactory<CalvarinaDbContext> _factory;

    public TeamStore(IDbContextFactory<CalvarinaDbContext> factory) => _factory = factory;

    public async Task<List<Team>> GetAllAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Teams.OrderBy(t => t.Id).Select(t => new Team(t.Id, t.Name, t.Color)).ToListAsync();
    }

    public async Task<Team> AddAsync(string name, string color)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var entity = new TeamEntity { Name = name, Color = color };
        db.Teams.Add(entity);
        await db.SaveChangesAsync();
        return new Team(entity.Id, entity.Name, entity.Color);
    }

    public async Task<bool> UpdateAsync(int id, string name, string color)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var entity = await db.Teams.FindAsync(id);
        if (entity == null) return false;
        entity.Name = name;
        entity.Color = color;
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var entity = await db.Teams.FindAsync(id);
        if (entity == null) return false;
        db.Teams.Remove(entity);
        // Le carte di quella squadra diventano neutre.
        await db.Cards.Where(c => c.TeamId == id).ExecuteUpdateAsync(s => s.SetProperty(c => c.TeamId, (int?)null));
        await db.SaveChangesAsync();
        return true;
    }
}
