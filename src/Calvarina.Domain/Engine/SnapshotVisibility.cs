using Calvarina.Contracts.Enums;
using Calvarina.Contracts.Lobby;
using Calvarina.Contracts.Settings;
using Calvarina.Contracts.State;

namespace Calvarina.Domain.Engine;

/// <summary>
/// Versione dello snapshot per un singolo telefono: durante la partita toglie i dati che le
/// impostazioni non permettono di vedere a quella squadra (morti, bandiere, punti, timer).
/// I propri contatori personali restano sempre visibili; a partita finita i risultati mostrano tutto.
/// </summary>
public static class SnapshotVisibility
{
    public static GameSnapshotDto ForDevice(GameSnapshotDto full, int deviceId)
    {
        if (full.Phase is not (GamePhase.PreGame or GamePhase.Countdown or GamePhase.InGame)) return full;
        if (full.Devices.FirstOrDefault(d => d.Id == deviceId) is not { } me) return full;

        int team = me.TeamId;
        var s = full.Settings;
        var copy = Copy(full);

        copy.Devices = full.Devices.Select(d => FilterDevice(d, deviceId, team, s)).ToList();

        if (full.Flags is { } flags)
        {
            var vis = s.CaptureFlag.FlagsVisibility;
            copy.Flags = new FlagStateDto
            {
                Flags = flags.Flags.Where(f => IsFlagVisible(f, team, vis)).ToList(),
                Scores = flags.Scores.Where(kv => vis.IsVisible(kv.Key == team)).ToDictionary(kv => kv.Key, kv => kv.Value)
            };
        }

        if (full.Domination is { } dom)
        {
            var d = s.Domination;
            bool timerVisible = dom.HolderTeamId is int holder && d.DecayTimerVisibility.IsVisible(holder == team);
            copy.Domination = new DominationStateDto
            {
                HolderTeamId = dom.HolderTeamId,
                HeldSinceMs = dom.HeldSinceMs,
                DecayAtMs = timerVisible ? dom.DecayAtMs : null,
                Scores = dom.Scores.Where(kv => d.PointsVisibility.IsVisible(kv.Key == team)).ToDictionary(kv => kv.Key, kv => kv.Value)
            };
        }

        if (full.Bomb is { } bomb)
        {
            bool attacker = team == bomb.AttackerTeamId;
            copy.Bomb = new BombStateDto
            {
                Status = bomb.Status,
                AttackerTeamId = bomb.AttackerTeamId,
                ArmedByTeamId = bomb.ArmedByTeamId,
                ExplodeAtMs = s.Bomb.TimerVisibility.IsVisible(attacker) ? bomb.ExplodeAtMs : null,
                HoldSinceMs = bomb.HoldSinceMs
            };
        }

        return copy;
    }

    private static DeviceDto FilterDevice(DeviceDto d, int deviceId, int team, GameSettingsDto s)
    {
        if (d.Id == deviceId) return d;
        bool own = d.TeamId == team;
        bool deathsVisible = s.Mode != GameMode.Deathmatch || s.Deathmatch.DeathsVisibility.IsVisible(own);
        bool capturesVisible = s.Mode != GameMode.CaptureFlag || s.CaptureFlag.FlagsVisibility.IsVisible(own);
        if (deathsVisible && capturesVisible) return d;
        return new DeviceDto
        {
            Id = d.Id,
            Name = d.Name,
            TeamId = d.TeamId,
            Connected = d.Connected,
            Ready = d.Ready,
            CardsVersion = d.CardsVersion,
            Deaths = deathsVisible ? d.Deaths : null,
            Captures = capturesVisible ? d.Captures : null
        };
    }

    /// <summary>Si vede una bandiera se è neutra o se riguarda (proprietario o squadra d'origine) una squadra visibile.</summary>
    private static bool IsFlagVisible(FlagStatusDto f, int team, TeamVisibilityDto vis)
    {
        if (f.OwnerTeamId == null && f.OriginalTeamId == null) return true;
        return (f.OwnerTeamId is int owner && vis.IsVisible(owner == team))
            || (f.OriginalTeamId is int original && vis.IsVisible(original == team));
    }

    private static GameSnapshotDto Copy(GameSnapshotDto s) => new()
    {
        GameId = s.GameId,
        Phase = s.Phase,
        Settings = s.Settings,
        Teams = s.Teams,
        Devices = s.Devices,
        CardsVersion = s.CardsVersion,
        TeamCheckInRequired = s.TeamCheckInRequired,
        CardsRequired = s.CardsRequired,
        CheckedInTeamIds = s.CheckedInTeamIds,
        Timing = s.Timing,
        Flags = s.Flags,
        Domination = s.Domination,
        Bomb = s.Bomb,
        Results = s.Results,
        ServerNowMs = s.ServerNowMs
    };
}
