using Calvarina.Contracts.Lobby;
using Calvarina.Contracts.Settings;
using Calvarina.Data.Stores;
using Calvarina.Domain.Common;
using Calvarina.Domain.Engine;
using Calvarina.Domain.Teams;

namespace Calvarina.Server.Api.Services;

/// <summary>
/// Modifiche alla configurazione: le salva nel database e le applica subito al motore di gioco.
/// </summary>
public sealed class ConfigurationService
{
    private readonly GameEngine _engine;
    private readonly TeamStore _teams;
    private readonly CardStore _cards;
    private readonly SettingsStore _settings;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public ConfigurationService(GameEngine engine, TeamStore teams, CardStore cards, SettingsStore settings)
    {
        _engine = engine;
        _teams = teams;
        _cards = cards;
        _settings = settings;
    }

    public async Task LoadAllAsync()
    {
        _engine.LoadSettings(await _settings.GetGameSettingsAsync());
        _engine.SetTeams(await _teams.GetAllAsync());
        _engine.SetCards(await _cards.GetAllAsync());
    }

    public Task<ActionResult> SaveSettingsAsync(GameSettingsDto settings) => Locked(async () =>
    {
        var result = _engine.UpdateSettings(settings);
        if (result.Ok) await _settings.SaveGameSettingsAsync(_engine.GetSettings());
        return result;
    });

    // ── Squadre ──

    public Task<ActionResult> AddTeamAsync(string? name, string? color) => Locked(async () =>
    {
        if (!_engine.CanEditTeams) return ActionResult.Fail("Le squadre non si possono modificare a partita avviata.");
        name = (name ?? "").Trim();
        color = (color ?? "").Trim().ToLowerInvariant();
        var check = TeamRules.Validate(_engine.GetTeams(), null, name, color);
        if (!check.Ok) return check;
        await _teams.AddAsync(name, color);
        _engine.SetTeams(await _teams.GetAllAsync());
        return ActionResult.Success("Squadra aggiunta.");
    });

    public Task<ActionResult> UpdateTeamAsync(int id, string? name, string? color) => Locked(async () =>
    {
        if (!_engine.CanEditTeams) return ActionResult.Fail("Le squadre non si possono modificare a partita avviata.");
        name = (name ?? "").Trim();
        color = (color ?? "").Trim().ToLowerInvariant();
        var check = TeamRules.Validate(_engine.GetTeams(), id, name, color);
        if (!check.Ok) return check;
        if (!await _teams.UpdateAsync(id, name, color)) return ActionResult.Fail("Squadra non trovata.");
        _engine.SetTeams(await _teams.GetAllAsync());
        return ActionResult.Success("Squadra aggiornata.");
    });

    public Task<ActionResult> DeleteTeamAsync(int id) => Locked(async () =>
    {
        if (!_engine.CanEditTeams) return ActionResult.Fail("Le squadre non si possono modificare a partita avviata.");
        if (_engine.GetTeams().Count <= GameRules.MinTeams) return ActionResult.Fail("Servono almeno 2 squadre.");
        if (_engine.IsTeamInUse(id)) return ActionResult.Fail("Ci sono dispositivi in questa squadra: spostali o espellili prima.");
        if (!await _teams.DeleteAsync(id)) return ActionResult.Fail("Squadra non trovata.");
        _engine.SetTeams(await _teams.GetAllAsync());
        _engine.SetCards(await _cards.GetAllAsync());
        return ActionResult.Success("Squadra eliminata.");
    });

    // ── Carte ──

    public Task<ActionResult> UpsertCardAsync(string? uid, string? label, int? teamId) => Locked(async () =>
    {
        uid = CardIds.Normalize(uid);
        if (uid.Length == 0) return ActionResult.Fail("Inserisci l'identificativo della carta.");
        if (teamId is int t && _engine.GetTeams().All(x => x.Id != t)) return ActionResult.Fail("Squadra non valida.");
        bool isNew = await _cards.UpsertAsync(uid, label ?? "", teamId);
        _engine.SetCards(await _cards.GetAllAsync());
        return ActionResult.Success(isNew ? "Carta aggiunta." : "Carta aggiornata.");
    });

    public Task<ActionResult> DeleteCardAsync(string uid) => Locked(async () =>
    {
        if (!await _cards.DeleteAsync(uid)) return ActionResult.Fail("Carta non trovata.");
        _engine.SetCards(await _cards.GetAllAsync());
        return ActionResult.Success("Carta eliminata.");
    });

    public Task<ActionResult> ClearCardsAsync() => Locked(async () =>
    {
        await _cards.ClearAsync();
        _engine.SetCards(await _cards.GetAllAsync());
        return ActionResult.Success("Tutte le carte sono state eliminate.");
    });

    public Task<int> ImportCardsAsync(IEnumerable<CardDto> cards) => Locked(async () =>
    {
        int added = await _cards.AddMissingAsync(cards);
        if (added > 0) _engine.SetCards(await _cards.GetAllAsync());
        return added;
    });

    private async Task<T> Locked<T>(Func<Task<T>> action)
    {
        await _lock.WaitAsync();
        try { return await action(); }
        finally { _lock.Release(); }
    }
}
