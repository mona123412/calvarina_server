using Microsoft.EntityFrameworkCore;

namespace CalvarinaServer.Data;

public class GameResult
{
    public int Id { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime EndedAt { get; set; }
    public string Mode { get; set; } = "";
    public int DurationMinutes { get; set; }
    public int PlayerCount { get; set; }
    public bool Valid { get; set; } = true;
    public string EndReason { get; set; } = "timer";
    public string PlayerData { get; set; } = "[]"; // JSON snapshot
}

public class AppDbContext : DbContext
{
    public DbSet<GameResult> GameResults => Set<GameResult>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<GameResult>().HasKey(g => g.Id);
    }
}
