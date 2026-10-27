using Calvarina.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Calvarina.Data.Stores;

public sealed class ConsoleBrowserStore
{
    private readonly IDbContextFactory<CalvarinaDbContext> _factory;

    public ConsoleBrowserStore(IDbContextFactory<CalvarinaDbContext> factory) => _factory = factory;

    public async Task AddAsync(string tokenHash, string label)
    {
        await using var db = await _factory.CreateDbContextAsync();
        db.ConsoleBrowsers.Add(new ConsoleBrowserEntity { TokenHash = tokenHash, Label = label, CreatedAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();
    }

    public async Task<bool> ExistsAsync(string tokenHash)
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.ConsoleBrowsers.AnyAsync(x => x.TokenHash == tokenHash);
    }

    public async Task<int> CountAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.ConsoleBrowsers.CountAsync();
    }

    public async Task ClearAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        await db.ConsoleBrowsers.ExecuteDeleteAsync();
    }
}
