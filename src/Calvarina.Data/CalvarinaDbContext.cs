using Calvarina.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Calvarina.Data;

public class CalvarinaDbContext : DbContext
{
    public CalvarinaDbContext(DbContextOptions<CalvarinaDbContext> options) : base(options) { }

    public DbSet<TeamEntity> Teams => Set<TeamEntity>();
    public DbSet<CardEntity> Cards => Set<CardEntity>();
    public DbSet<SettingEntity> Settings => Set<SettingEntity>();
    public DbSet<AdminCredentialEntity> AdminCredentials => Set<AdminCredentialEntity>();
    public DbSet<ConsoleBrowserEntity> ConsoleBrowsers => Set<ConsoleBrowserEntity>();
    public DbSet<GameRecordEntity> GameRecords => Set<GameRecordEntity>();
    public DbSet<GameTeamResultEntity> GameTeamResults => Set<GameTeamResultEntity>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<TeamEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Name).IsUnique();
        });
        b.Entity<CardEntity>().HasKey(x => x.Uid);
        b.Entity<SettingEntity>().HasKey(x => x.Key);
        b.Entity<AdminCredentialEntity>().HasKey(x => x.Id);
        b.Entity<ConsoleBrowserEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.TokenHash).IsUnique();
        });
        b.Entity<GameRecordEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.EndedAtUtc);
            e.HasMany(x => x.Teams).WithOne().HasForeignKey(t => t.GameRecordId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<GameTeamResultEntity>().HasKey(x => x.Id);
    }
}
