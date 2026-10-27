using Calvarina.Contracts.Enums;
using Calvarina.Contracts.Results;
using Calvarina.Domain.Devices;
using Calvarina.Domain.Modes;
using Calvarina.Domain.Teams;

namespace Calvarina.Domain.Engine;

/// <summary>Trasforma l'esito calcolato dalla modalità nel risultato finale da mostrare e salvare.</summary>
public static class ResultBuilder
{
    public static GameResultDto Build(int gameId, GameMode mode, GameEndReason reason, bool valid,
        ModeOutcome outcome, IReadOnlyList<Team> participants, IEnumerable<Device> devices, double durationMs)
    {
        var deviceList = devices.Where(d => participants.Any(t => t.Id == d.TeamId)).ToList();

        var teams = participants.Select(t => new TeamResultDto
        {
            TeamId = t.Id,
            Name = t.Name,
            Color = t.Color,
            Score = Math.Round(outcome.Scores.GetValueOrDefault(t.Id), 1),
            Deaths = deviceList.Where(d => d.TeamId == t.Id).Sum(d => d.Deaths),
            Captures = deviceList.Where(d => d.TeamId == t.Id).Sum(d => d.Captures),
            Players = deviceList.Count(d => d.TeamId == t.Id)
        }).ToList();

        var winners = valid ? (outcome.Winners ?? PickByScore(teams, outcome.LowerIsBetter)) : new List<int>();

        teams = outcome.LowerIsBetter
            ? teams.OrderBy(t => t.Score).ToList()
            : teams.OrderByDescending(t => t.Score).ToList();

        return new GameResultDto
        {
            GameId = gameId,
            Mode = mode,
            Reason = reason,
            Valid = valid,
            WinnerTeamIds = winners,
            ScoreLabel = outcome.ScoreLabel,
            LowerIsBetter = outcome.LowerIsBetter,
            DurationSeconds = Math.Round(durationMs / 1000.0),
            Teams = teams,
            Devices = deviceList
                .Select(d => new DeviceResultDto { Name = d.Name, TeamId = d.TeamId, Deaths = d.Deaths, Captures = d.Captures })
                .OrderBy(d => d.TeamId).ThenBy(d => d.Name).ToList(),
            Summary = BuildSummary(valid, reason, winners, participants, outcome.Summary)
        };
    }

    /// <summary>Vince chi ha il punteggio migliore; se tutti sono pari è un pareggio (nessun vincitore).</summary>
    private static List<int> PickByScore(List<TeamResultDto> teams, bool lowerIsBetter)
    {
        if (teams.Count == 0) return new();
        double best = lowerIsBetter ? teams.Min(t => t.Score) : teams.Max(t => t.Score);
        var winners = teams.Where(t => t.Score == best).Select(t => t.TeamId).ToList();
        return winners.Count == teams.Count ? new() : winners;
    }

    private static string BuildSummary(bool valid, GameEndReason reason, List<int> winners, IReadOnlyList<Team> teams, string modeSummary)
    {
        if (!valid) return "Partita interrotta: risultato non valido.";
        string reasonText = reason switch
        {
            GameEndReason.TimeUp => "Tempo scaduto",
            GameEndReason.AdminEnded => "Terminata dall'organizzatore",
            GameEndReason.AllFlagsCaptured => "Tutte le bandiere sono state prese",
            GameEndReason.BombArmed => "Bomba innescata",
            GameEndReason.BombExploded => "La bomba è esplosa",
            GameEndReason.BombDefused => "Bomba disinnescata",
            _ => ""
        };
        string winnerText = winners.Count == 0
            ? "Pareggio"
            : "Vince: " + string.Join(", ", winners.Select(id => teams.FirstOrDefault(t => t.Id == id)?.Name ?? "?"));
        return string.Join(" — ", new[] { reasonText, winnerText, modeSummary }.Where(x => !string.IsNullOrEmpty(x)));
    }
}
