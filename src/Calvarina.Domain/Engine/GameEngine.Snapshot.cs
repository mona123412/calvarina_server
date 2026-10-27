using Calvarina.Contracts.Enums;
using Calvarina.Contracts.Lobby;
using Calvarina.Contracts.State;

namespace Calvarina.Domain.Engine;

/// <summary>Costruzione della fotografia pubblica dello stato.</summary>
public sealed partial class GameEngine
{
    public GameSnapshotDto GetSnapshot() => Run(BuildSnapshot);

    private GameSnapshotDto BuildSnapshot()
    {
        var now = _clock.NowMs;
        bool hasGame = _mode != null && Phase != GamePhase.Lobby;
        var settings = hasGame ? _activeSettings : _settings;

        var snapshot = new GameSnapshotDto
        {
            GameId = GameId,
            Phase = Phase,
            Settings = SettingsNormalizer.ToPublic(settings),
            Teams = _teams.Select(t => new TeamDto { Id = t.Id, Name = t.Name, Color = t.Color }).ToList(),
            Devices = _devices.All.OrderBy(d => d.Id).Select(d => new DeviceDto
            {
                Id = d.Id,
                Name = d.Name,
                TeamId = d.TeamId,
                Connected = d.Connected,
                Ready = d.Ready,
                CardsVersion = d.CardsVersion,
                Deaths = d.Deaths,
                Captures = d.Captures
            }).ToList(),
            CardsVersion = _cards.Version,
            TeamCheckInRequired = hasGame && _mode!.RequiresTeamCheckIn,
            CardsRequired = hasGame && _mode!.RequiresCards,
            CheckedInTeamIds = _checkedInTeams.ToList(),
            Timing = BuildTiming(now, settings.DurationMinutes),
            Results = Phase == GamePhase.Results ? _lastResult : null,
            ServerNowMs = now
        };

        if (hasGame) _mode!.FillSnapshot(snapshot, now);
        return snapshot;
    }

    private TimingDto BuildTiming(double now, int durationMinutes)
    {
        if (Phase == GamePhase.Lobby)
        {
            double duration = durationMinutes * 60_000.0;
            return new TimingDto { DurationMs = duration, RemainingMs = duration };
        }

        return new TimingDto
        {
            DurationMs = _timer.DurationMs,
            RemainingMs = _timer.RemainingMs(now),
            StartAtMs = Phase == GamePhase.Countdown ? _countdownStartAtMs : null,
            EndAtMs = Phase == GamePhase.InGame ? _timer.EndAtMs : null,
            Running = Phase == GamePhase.InGame && _timer.Running && !_timer.Suspended
        };
    }
}
