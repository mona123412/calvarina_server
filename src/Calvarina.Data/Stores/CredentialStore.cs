using Calvarina.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Calvarina.Data.Stores;

public sealed class CredentialStore
{
    private readonly IDbContextFactory<CalvarinaDbContext> _factory;

    public CredentialStore(IDbContextFactory<CalvarinaDbContext> factory) => _factory = factory;

    public async Task<AdminCredentialEntity> GetAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.AdminCredentials.AsNoTracking().FirstOrDefaultAsync(x => x.Id == 1)
               ?? new AdminCredentialEntity { Id = 1 };
    }

    public async Task SaveAsync(string? passwordHash, bool requirePassword)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var row = await db.AdminCredentials.FirstOrDefaultAsync(x => x.Id == 1);
        if (row == null)
        {
            row = new AdminCredentialEntity { Id = 1 };
            db.AdminCredentials.Add(row);
        }
        row.PasswordHash = passwordHash;
        row.RequirePassword = requirePassword;
        row.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
    }
}
