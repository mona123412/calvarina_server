using Calvarina.Contracts.Enums;
using Calvarina.Contracts.Realtime.Messages;
using Calvarina.Contracts.State;
using Calvarina.Domain.Common;

namespace Calvarina.Domain.Modes.Domination;

/// <summary>Dominio: dalla pagina game si indica quale squadra tiene il punto; vince chi accumula più punti.</summary>
public sealed class DominationMode : GameModeBase
{
    private readonly IDominationScorer _scorer;
    private readonly Dictionary<int, double> _banked = new();
    private int? _holder;
    private double _heldSinceMs;

    public DominationMode(IModeContext context) : base(context)
    {
        var s = context.Settings.Domination;
        _scorer = s.Scoring == DominationScoring.Exponential
            ? new ExponentialDominationScorer(s.ExponentStepSeconds)
            : new LinearDominationScorer();
    }

    public override GameMode Kind => GameMode.Domination;

    /// <summary>teamId = 0 libera il punto (nessuno lo tiene).</summary>
    public override ActionResult ClaimDomination(int teamId, double nowMs)
    {
        int? newHolder = teamId == 0 ? null : teamId;
        if (newHolder is int id && Context.Participants.All(t => t.Id != id))
            return ActionResult.Fail("Squadra non in partita.");
        if (newHolder == _holder) return ActionResult.Success();

        CloseStreak(nowMs);
        _holder = newHolder;
        _heldSinceMs = nowMs;

        var name = Context.Participants.FirstOrDefault(t => t.Id == newHolder)?.Name;
        Context.Publish(new GameEventMessage
        {
            Kind = GameEventKinds.DominationChanged,
            TeamId = newHolder,
            Text = name == null ? "Punto libero" : $"La squadra {name} ha il dominio"
        });
        Context.MarkChanged();
        return ActionResult.Success();
    }

    /// <summary>Il tempo conta solo a partita in corso: a ogni stop/fine la striscia si chiude.</summary>
    public override void OnRoundStopped(double nowMs) => CloseStreak(nowMs);
    public override void OnRoundStarted(double nowMs) => _heldSinceMs = nowMs;
    public override void OnFinishing(double nowMs) => CloseStreak(nowMs);

    private void CloseStreak(double nowMs)
    {
        if (_holder is not int id) return;
        _banked[id] = _banked.GetValueOrDefault(id) + _scorer.StreakPoints((nowMs - _heldSinceMs) / 1000.0);
        _heldSinceMs = nowMs;
    }

    private double CurrentScore(int teamId, double nowMs)
    {
        double score = _banked.GetValueOrDefault(teamId);
        if (_holder == teamId) score += _scorer.StreakPoints((nowMs - _heldSinceMs) / 1000.0);
        return score;
    }

    public override void FillSnapshot(GameSnapshotDto snapshot, double nowMs)
    {
        snapshot.Domination = new DominationStateDto
        {
            HolderTeamId = _holder,
            HeldSinceMs = _holder.HasValue ? _heldSinceMs : null,
            Scores = Context.Participants.ToDictionary(t => t.Id, t => Math.Floor(CurrentScore(t.Id, nowMs)))
        };
    }

    public override ModeOutcome ComputeOutcome(GameEndReason reason, double nowMs) => new()
    {
        Scores = Context.Participants.ToDictionary(t => t.Id, t => Math.Floor(_banked.GetValueOrDefault(t.Id))),
        ScoreLabel = "Punti dominio"
    };
}
