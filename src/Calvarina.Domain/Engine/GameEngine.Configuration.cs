using Calvarina.Contracts.Settings;
using Calvarina.Domain.Cards;
using Calvarina.Domain.Common;
using Calvarina.Domain.Teams;

namespace Calvarina.Domain.Engine;

/// <summary>Configurazione: impostazioni, squadre e carte.</summary>
public sealed partial class GameEngine
{
    public GameSettingsDto GetSettings() => Run(() => SettingsNormalizer.Clone(_settings));

    /// <summary>Impostazioni della partita in corso complete di dati riservati (per la pagina game).</summary>
    public GameSettingsDto GetActiveSettings() =>
        Run(() => SettingsNormalizer.Clone(_mode != null ? _activeSettings : _settings));

    public ActionResult UpdateSettings(GameSettingsDto settings) => Run(() =>
    {
        if (IsGameActive) return ActionResult.Fail("Non si possono cambiare le impostazioni a partita avviata.");
        _settings = SettingsNormalizer.Normalize(settings);
        MarkChanged();
        return ActionResult.Success("Impostazioni salvate.");
    });

    /// <summary>Caricamento iniziale dal database (nessun controllo di fase).</summary>
    public void LoadSettings(GameSettingsDto settings) => Run(() =>
    {
        _settings = SettingsNormalizer.Normalize(settings);
        MarkChanged();
    });

    public IReadOnlyList<Team> GetTeams() => Run(() => (IReadOnlyList<Team>)_teams.ToList());

    public void SetTeams(IEnumerable<Team> teams) => Run(() =>
    {
        _teams = teams.OrderBy(t => t.Id).ToList();
        MarkChanged();
    });

    public bool IsTeamInUse(int teamId) => Run(() =>
        _devices.All.Any(d => d.TeamId == teamId) || (IsGameActive && IsParticipant(teamId)));

    public bool CanEditTeams => !IsGameActive;

    public (int Version, List<RegisteredCard> Cards) GetCards() => Run(() => (_cards.Version, _cards.All.ToList()));

    public void SetCards(IEnumerable<RegisteredCard> cards) => Run(() =>
    {
        _cards.ReplaceAll(cards);
        MarkChanged();
    });

    public GameSecrets GetSecrets() => Run(() => _secrets);
}
