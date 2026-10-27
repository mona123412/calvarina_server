using Calvarina.Contracts.Enums;
using Calvarina.Contracts.Realtime;
using Calvarina.Contracts.Realtime.Messages;
using Calvarina.Contracts.State;
using Calvarina.Domain.Common;

namespace Calvarina.Domain.Modes.Bomb;

/// <summary>
/// Bomba: la squadra attaccante la innesca con la carta-chiave (o il codice). A quel punto
/// la partita finisce subito oppure parte il timer di esplosione e chi difende deve disinnescarla
/// dalla pagina game (tasto da tenere premuto o minigioco).
/// </summary>
public sealed class BombMode : GameModeBase
{
    private BombStatus _status = BombStatus.Idle;
    private int? _armedBy;
    private double? _explodeAtMs;
    private double? _holdSinceMs;

    public BombMode(IModeContext context) : base(context) { }

    public override GameMode Kind => GameMode.Bomb;

    private int AttackerTeamId => Context.Settings.Bomb.AttackerTeamId;
    public override bool RequiresCards => Context.Settings.Bomb.UseNfc;

    public override string? ValidateStart()
    {
        if (Context.Participants.All(t => t.Id != AttackerTeamId))
            return "Bomba: scegli una squadra attaccante che abbia almeno un dispositivo collegato.";
        if (Context.Settings.Bomb.UseNfc && Context.Cards.All.Count == 0)
            return "Bomba con NFC: registra almeno una carta da usare come chiave.";
        return null;
    }

    public override void Initialize()
    {
        if (!Context.Settings.Bomb.UseNfc)
            Context.Secrets.BombArmCode = RandomCodeGenerator.GenerateOne(4);
    }

    public override ScanResultMessage ArmBomb(int? teamId, string? uid, string? code, double nowMs)
    {
        const string action = MessageTypes.BombArmScan;
        if (_status != BombStatus.Idle)
            return Scan(action, ScanOutcome.NotAllowedNow, "La bomba è già stata innescata.");

        int armingTeam = teamId ?? AttackerTeamId;
        if (armingTeam != AttackerTeamId)
            return Scan(action, ScanOutcome.WrongTeam, "Solo la squadra attaccante può innescare la bomba.");

        if (Context.Settings.Bomb.UseNfc)
        {
            var card = Context.Cards.Find(uid);
            if (card == null) return Scan(action, ScanOutcome.NotRegistered, "Carta non registrata: non può innescare la bomba.");
            if (card.TeamId is int owner && owner != AttackerTeamId)
                return Scan(action, ScanOutcome.WrongTeam, "Questa carta appartiene a un'altra squadra.");
        }
        else if ((code ?? "").Trim() != Context.Secrets.BombArmCode)
        {
            return Scan(action, ScanOutcome.InvalidCode, "Codice di innesco errato.");
        }

        _armedBy = armingTeam;
        _status = BombStatus.Armed;
        Context.Publish(new GameEventMessage { Kind = GameEventKinds.BombArmed, TeamId = armingTeam, Text = "Bomba innescata!" });

        if (Context.Settings.Bomb.EndOnArm)
        {
            Context.Finish(GameEndReason.BombArmed);
            return Scan(action, ScanOutcome.Accepted, "Bomba innescata: partita finita!");
        }

        _explodeAtMs = nowMs + Context.Settings.Bomb.FuseSeconds * 1000.0;
        Context.SuspendGameClock();
        Context.MarkChanged();
        return Scan(action, ScanOutcome.Accepted, "Bomba innescata!");
    }

    public override void OnTick(double nowMs)
    {
        if (_status != BombStatus.Armed) return;

        if (_holdSinceMs is { } since && nowMs - since >= Context.Settings.Bomb.HoldSeconds * 1000.0)
        {
            Defuse();
            return;
        }
        if (_explodeAtMs is { } at && nowMs >= at)
        {
            _status = BombStatus.Exploded;
            Context.Publish(new GameEventMessage { Kind = GameEventKinds.BombExploded, Text = "BOOM! La bomba è esplosa." });
            Context.Finish(GameEndReason.BombExploded);
        }
    }

    public override ActionResult StartDefuseHold(double nowMs)
    {
        if (_status != BombStatus.Armed) return ActionResult.Fail("La bomba non è innescata.");
        if (Context.Settings.Bomb.DefuseMethod != BombDefuseMethod.HoldButton) return NotAvailable();
        _holdSinceMs ??= nowMs;
        Context.MarkChanged();
        return ActionResult.Success();
    }

    public override ActionResult StopDefuseHold(double nowMs)
    {
        if (_holdSinceMs == null) return ActionResult.Success();
        _holdSinceMs = null;
        Context.MarkChanged();
        return ActionResult.Success();
    }

    public override ActionResult CompleteMinigame(double nowMs)
    {
        if (_status != BombStatus.Armed) return ActionResult.Fail("La bomba non è innescata.");
        if (Context.Settings.Bomb.DefuseMethod == BombDefuseMethod.HoldButton) return NotAvailable();
        Defuse();
        return ActionResult.Success("Bomba disinnescata!");
    }

    private void Defuse()
    {
        _status = BombStatus.Defused;
        _holdSinceMs = null;
        Context.Publish(new GameEventMessage { Kind = GameEventKinds.BombDefused, Text = "Bomba disinnescata!" });
        Context.Finish(GameEndReason.BombDefused);
    }

    public override void FillSnapshot(GameSnapshotDto snapshot, double nowMs)
    {
        snapshot.Bomb = new BombStateDto
        {
            Status = _status,
            AttackerTeamId = AttackerTeamId,
            ArmedByTeamId = _armedBy,
            ExplodeAtMs = _explodeAtMs,
            ShowTimerOnDevices = Context.Settings.Bomb.ShowTimerOnDevices,
            DefuseHoldSinceMs = _holdSinceMs
        };
    }

    public override ModeOutcome ComputeOutcome(GameEndReason reason, double nowMs)
    {
        var attackers = new List<int> { AttackerTeamId };
        var defenders = Context.Participants.Select(t => t.Id).Where(id => id != AttackerTeamId).ToList();

        List<int> winners = reason switch
        {
            GameEndReason.BombArmed or GameEndReason.BombExploded => attackers,
            GameEndReason.BombDefused or GameEndReason.TimeUp => defenders,
            _ => new List<int>()
        };

        return new ModeOutcome
        {
            Scores = Context.Participants.ToDictionary(t => t.Id, t => winners.Contains(t.Id) ? 1.0 : 0.0),
            Winners = winners,
            ScoreLabel = "Vittoria"
        };
    }
}
