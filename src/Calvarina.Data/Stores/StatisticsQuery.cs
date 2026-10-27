using Calvarina.Data.Views;
using Microsoft.EntityFrameworkCore;

namespace Calvarina.Data.Stores;

/// <summary>Statistiche aggregate sulle partite valide salvate nel database.</summary>
public sealed class StatisticsQuery
{
    private readonly IDbContextFactory<CalvarinaDbContext> _factory;

    public StatisticsQuery(IDbContextFactory<CalvarinaDbContext> factory) => _factory = factory;

    public async Task<GameStatistics> ComputeAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        var games = await db.GameRecords.AsNoTracking().Include(g => g.Teams).ToListAsync();
        var valid = games.Where(g => g.Valid).ToList();

        var stats = new GameStatistics
        {
            TotalGames = games.Count,
            ValidGames = valid.Count,
            InterruptedGames = games.Count - valid.Count,
            AverageDurationMinutes = valid.Count == 0 ? 0 : Math.Round(valid.Average(g => g.DurationSeconds) / 60.0, 1),
            AveragePlayers = valid.Count == 0 ? 0 : Math.Round(valid.Average(g => g.PlayerCount), 1)
        };

        stats.GamesByMode = valid.GroupBy(g => g.Mode)
            .Select(g => new LabelValue(g.Key, g.Count())).OrderByDescending(x => x.Value).ToList();

        stats.WinsByTeam = valid.SelectMany(g => g.Teams)
            .GroupBy(t => t.TeamName, StringComparer.OrdinalIgnoreCase)
            .Select(g => new TeamStatistic
            {
                TeamName = g.First().TeamName,
                Color = g.Last().Color,
                Games = g.Count(),
                Wins = g.Count(t => t.Winner),
                AverageScore = Math.Round(g.Average(t => t.Score), 1),
                TotalDeaths = g.Sum(t => t.Deaths),
                TotalCaptures = g.Sum(t => t.Captures)
            })
            .OrderByDescending(t => t.Wins).ToList();

        var since = DateTime.UtcNow.Date.AddDays(-29);
        stats.GamesPerDay = Enumerable.Range(0, 30)
            .Select(i => since.AddDays(i))
            .Select(day => new LabelValue(day.ToString("dd/MM"), games.Count(g => g.EndedAtUtc.Date == day)))
            .ToList();

        stats.AverageDurationByMode = valid.GroupBy(g => g.Mode)
            .Select(g => new LabelValue(g.Key, Math.Round(g.Average(x => x.DurationSeconds) / 60.0, 1))).ToList();

        return stats;
    }
}
