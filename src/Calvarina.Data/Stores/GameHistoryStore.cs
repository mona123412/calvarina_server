using System.Text.Json;
using Calvarina.Contracts.Realtime;
using Calvarina.Contracts.Results;
using Calvarina.Data.Entities;
using Calvarina.Data.Views;
using Microsoft.EntityFrameworkCore;

namespace Calvarina.Data.Stores;

public sealed class GameHistoryStore
{
    private readonly IDbContextFactory<CalvarinaDbContext> _factory;

    public GameHistoryStore(IDbContextFactory<CalvarinaDbContext> factory) => _factory = factory;

    public async Task SaveAsync(GameResultDto result)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var record = new GameRecordEntity
        {
            EndedAtUtc = DateTime.UtcNow,
            Mode = result.Mode.ToString(),
            Reason = result.Reason.ToString(),
            Valid = result.Valid,
            DurationSeconds = result.DurationSeconds,
            PlayerCount = result.Devices.Count,
            Summary = result.Summary,
            ResultJson = JsonSerializer.Serialize(result, RealtimeJson.Options),
            Teams = result.Teams.Select(t => new GameTeamResultEntity
            {
                TeamName = t.Name,
                Color = t.Color,
                Score = t.Score,
                Winner = result.WinnerTeamIds.Contains(t.TeamId),
                Deaths = t.Deaths,
                Captures = t.Captures,
                Players = t.Players
            }).ToList()
        };
        db.GameRecords.Add(record);
        await db.SaveChangesAsync();
    }

    public async Task<List<GameHistoryItem>> ListAsync(int take)
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.GameRecords.OrderByDescending(g => g.EndedAtUtc).Take(take)
            .Select(g => new GameHistoryItem
            {
                Id = g.Id,
                EndedAtUtc = g.EndedAtUtc,
                Mode = g.Mode,
                Reason = g.Reason,
                Valid = g.Valid,
                DurationSeconds = g.DurationSeconds,
                PlayerCount = g.PlayerCount,
                Summary = g.Summary
            }).ToListAsync();
    }

    public async Task<GameResultDto?> GetResultAsync(int id)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var json = await db.GameRecords.Where(g => g.Id == id).Select(g => g.ResultJson).FirstOrDefaultAsync();
        return json == null ? null : JsonSerializer.Deserialize<GameResultDto>(json, RealtimeJson.Options);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var record = await db.GameRecords.Include(g => g.Teams).FirstOrDefaultAsync(g => g.Id == id);
        if (record == null) return false;
        db.GameRecords.Remove(record);
        await db.SaveChangesAsync();
        return true;
    }
}
