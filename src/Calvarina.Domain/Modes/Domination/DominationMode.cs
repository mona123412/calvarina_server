using Calvarina.Contracts.Enums;
using Calvarina.Contracts.Realtime.Messages;
using Calvarina.Contracts.Settings;
using Calvarina.Contracts.State;
using Calvarina.Domain.Common;

namespace Calvarina.Domain.Modes.Domination;

/// <summary>
/// Dominio: dalla pagina game si indica quale squadra tiene il punto; vince chi accumula più punti.
/// Opzione "scadenza": se la squadra non riconferma il punto entro N secondi dall'ultimo clic,
/// il punto torna libero.
/// </summary>
public sealed class DominationMode : GameModeBase
{
    private readonly IDominationScorer _scorer;
    private readonly Dictionary<int, double> _banked = new();
    private int? _holder;
    private double _heldSinceMs;
    private double _lastClaimMs;

    public DominationMode(IModeContext context) : base(context)
    {
        var s = context.Settings.Domination;
        _scorer = s.Scoring == DominationScoring.Exponential
            ? new ExponentialDominationScorer(s.ExponentStepSeconds)
            : new LinearDominationScorer();
    }

    public override GameMode Kind => GameMode.Domination;

    private DominationSettingsDto Settings => Context.Settings.Domination;

    private double? DecayAtMs => Settings.DecayEnabled && _holder.HasValue
        ? _lastClaimMs + Settings.DecaySeconds * 1000.0
        : null;

    public override ActionResult ClaimDomination(int teamId, double nowMs)
    {
        if (Context.Participants.All(t => t.Id != teamId))
            return ActionResult.Fail("Scegli una squadra in partita.");
        if (teamId == _holder)
        {
            // Riconferma: il tempo prima che il punto torni libero riparte da adesso.
            _lastClaimMs = nowMs;
            Context.MarkChanged();
            return ActionResult.Success();
        }
        ChangeHolder(teamId, nowMs);
        return ActionResult.Success();
    }

    public override void OnTick(double nowMs)
    {
        // Scadenza: i punti contano fino all'istante esatto in cui il punto torna libero.
        if (DecayAtMs is { } decayAt && nowMs >= decayAt)
            ChangeHolder(null, decayAt);
    }

    private void ChangeHolder(int? newHolder, double atMs)
    {
        CloseStreak(atMs);
        _holder = newHolder;
        _heldSinceMs = atMs;
        _lastClaimMs = atMs;
        var name = Context.Participants.FirstOrDefault(t => t.Id == newHolder)?.Name;
        Context.Publish(new GameEventMessage
        {
            Kind = GameEventKinds.DominationChanged,
            TeamId = newHolder,
            Text = name == null ? "Il punto è tornato libero" : $"La squadra {name} ha il dominio"
        });
        Context.MarkChanged();
    }

    /// <summary>Il tempo conta solo a partita in corso: a ogni stop/fine la striscia si chiude.</summary>
    public override void OnRoundStopped(double nowMs) => CloseStreak(nowMs);

    public override void OnRoundStarted(double nowMs)
    {
        _heldSinceMs = nowMs;
        _lastClaimMs = nowMs;
    }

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
            DecayAtMs = DecayAtMs,
            Scores = Context.Participants.ToDictionary(t => t.Id, t => Math.Floor(CurrentScore(t.Id, nowMs)))
        };
    }

    public override ModeOutcome ComputeOutcome(GameEndReason reason, double nowMs) => new()
    {
        Scores = Context.Participants.ToDictionary(t => t.Id, t => Math.Floor(_banked.GetValueOrDefault(t.Id))),
        ScoreLabel = "Punti dominio"
    };
}
