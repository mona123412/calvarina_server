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

    private readonly string _dbPath;

    public AppDbContext()
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "data");
        Directory.CreateDirectory(dir);
        _dbPath = Path.Combine(dir, "calvarina.db");
    }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        options.UseSqlite($"Data Source={_dbPath}");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<GameResult>().HasKey(g => g.Id);
    }
}
