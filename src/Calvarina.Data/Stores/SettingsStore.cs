using System.Text.Json;
using Calvarina.Contracts.Realtime;
using Calvarina.Contracts.Settings;
using Calvarina.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Calvarina.Data.Stores;

public sealed class SettingsStore
{
    private const string GameSettingsKey = "game-settings";
    private readonly IDbContextFactory<CalvarinaDbContext> _factory;

    public SettingsStore(IDbContextFactory<CalvarinaDbContext> factory) => _factory = factory;

    public async Task<GameSettingsDto> GetGameSettingsAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        var row = await db.Settings.FindAsync(GameSettingsKey);
        if (row == null) return new GameSettingsDto();
        try { return JsonSerializer.Deserialize<GameSettingsDto>(row.Value, RealtimeJson.Options) ?? new(); }
        catch (JsonException) { return new GameSettingsDto(); }
    }

    public async Task SaveGameSettingsAsync(GameSettingsDto settings)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var json = JsonSerializer.Serialize(settings, RealtimeJson.Options);
        var row = await db.Settings.FindAsync(GameSettingsKey);
        if (row == null) db.Settings.Add(new SettingEntity { Key = GameSettingsKey, Value = json });
        else row.Value = json;
        await db.SaveChangesAsync();
    }
}
