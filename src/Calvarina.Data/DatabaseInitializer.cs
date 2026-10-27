using Calvarina.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Calvarina.Data;

/// <summary>Crea il database al primo avvio e inserisce le due squadre di default.</summary>
public sealed class DatabaseInitializer
{
    private readonly IDbContextFactory<CalvarinaDbContext> _factory;

    public DatabaseInitializer(IDbContextFactory<CalvarinaDbContext> factory) => _factory = factory;

    public async Task InitializeAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        await db.Database.EnsureCreatedAsync();

        if (!await db.Teams.AnyAsync())
        {
            db.Teams.AddRange(
                new TeamEntity { Name = "Rossa", Color = "#ef4444" },
                new TeamEntity { Name = "Blu", Color = "#3b82f6" });
        }
        if (!await db.AdminCredentials.AnyAsync())
            db.AdminCredentials.Add(new AdminCredentialEntity { Id = 1, RequirePassword = true, UpdatedAtUtc = DateTime.UtcNow });

        await db.SaveChangesAsync();
    }
}
