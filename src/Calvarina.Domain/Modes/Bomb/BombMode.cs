using Calvarina.Contracts.Enums;
using Calvarina.Contracts.Realtime;
using Calvarina.Contracts.Realtime.Messages;
using Calvarina.Contracts.Settings;
using Calvarina.Contracts.State;
using Calvarina.Domain.Common;
using Calvarina.Domain.Devices;

namespace Calvarina.Domain.Modes.Bomb;

/// <summary>
/// Bomba: la squadra attaccante la innesca con la carta-chiave o con il codice (che senza NFC
/// compare sui telefoni attaccanti), eventualmente superando una prova sulla pagina game.
/// A quel punto la partita finisce subito oppure parte il timer di esplosione e chi difende
/// deve disinnescarla dalla pagina game (tasto da tenere premuto o minigioco).
/// </summary>
public sealed class BombMode : GameModeBase
{
    private BombStatus _status = BombStatus.Idle;
    private int? _armedBy;
    private double? _explodeAtMs;
    private double? _holdSinceMs;
    private string? _armCode;

    public BombMode(IModeContext context) : base(context) { }

    public override GameMode Kind => GameMode.Bomb;

    private BombSettingsDto Settings => Context.Settings.Bomb;
    private int AttackerTeamId => Settings.AttackerTeamId;

    /// <summary>Prova in corso sulla pagina game: innesco, disinnesco o nessuna.</summary>
    private BombChallengeDto? ActiveChallenge => _status switch
    {
        BombStatus.Arming => Settings.Arm,
        BombStatus.Armed => Settings.Defuse,
        _ => null
    };

    public override bool RequiresCards => Settings.UseNfc;

    public override string? ValidateStart()
    {
        if (Context.Participants.All(t => t.Id != AttackerTeamId))
            return "Bomba: scegli una squadra attaccante che abbia almeno un dispositivo collegato.";
        if (Settings.UseNfc && Context.Cards.All.Count == 0)
            return "Bomba con NFC: registra almeno una carta da usare come chiave.";
        return null;
    }

    public override void Initialize()
    {
        if (!Settings.UseNfc)
            _armCode = RandomCodeGenerator.GenerateOne(4);
    }

    public override ScanResultMessage ArmBomb(int? teamId, string? uid, string? code, double nowMs)
    {
        const string action = MessageTypes.BombArmScan;
        if (_status == BombStatus.Arming)
            return Scan(action, ScanOutcome.NotAllowedNow, "Innesco già in corso sulla pagina di gioco.");
        if (_status != BombStatus.Idle)
            return Scan(action, ScanOutcome.NotAllowedNow, "La bomba è già stata innescata.");

        int armingTeam = teamId ?? AttackerTeamId;
        if (armingTeam != AttackerTeamId)
            return Scan(action, ScanOutcome.WrongTeam, "Solo la squadra attaccante può innescare la bomba.");

        if (Settings.UseNfc)
        {
            var card = Context.Cards.Find(uid);
            if (card == null) return Scan(action, ScanOutcome.NotRegistered, "Carta non registrata: non può innescare la bomba.");
            if (card.TeamId is int owner && owner != AttackerTeamId)
                return Scan(action, ScanOutcome.WrongTeam, "Questa carta appartiene a un'altra squadra.");
        }
        else if ((code ?? "").Trim() != _armCode)
        {
            return Scan(action, ScanOutcome.InvalidCode, "Codice di innesco errato.");
        }

        _armedBy = armingTeam;
        if (Settings.Arm.Method != BombChallengeMethod.None)
        {
            _status = BombStatus.Arming;
            _holdSinceMs = null;
            Context.Publish(new GameEventMessage { Kind = GameEventKinds.BombArming, TeamId = armingTeam, Text = "Innesco della bomba in corso!" });
            Context.MarkChanged();
            return Scan(action, ScanOutcome.Accepted, "Accesso alla bomba riuscito: completa la prova di innesco sulla pagina di gioco.");
        }

        CompleteArming(nowMs);
        return Scan(action, ScanOutcome.Accepted, Settings.EndOnArm ? "Bomba innescata: partita finita!" : "Bomba innescata!");
    }

    private void CompleteArming(double nowMs)
    {
        _status = BombStatus.Armed;
        _holdSinceMs = null;
        Context.Publish(new GameEventMessage { Kind = GameEventKinds.BombArmed, TeamId = _armedBy, Text = "Bomba innescata!" });
        if (Settings.EndOnArm)
        {
            Context.Finish(GameEndReason.BombArmed);
            return;
        }
        _explodeAtMs = nowMs + Settings.FuseSeconds * 1000.0;
        Context.SuspendGameClock();
        Context.MarkChanged();
    }

    public override void OnTick(double nowMs)
    {
        if (ActiveChallenge is { Method: BombChallengeMethod.HoldButton } challenge
            && _holdSinceMs is { } since && nowMs - since >= challenge.HoldSeconds * 1000.0)
        {
            CompleteChallenge(since + challenge.HoldSeconds * 1000.0);
            return;
        }
        if (_status == BombStatus.Armed && _explodeAtMs is { } at && nowMs >= at)
        {
            _status = BombStatus.Exploded;
            Context.Publish(new GameEventMessage { Kind = GameEventKinds.BombExploded, Text = "BOOM! La bomba è esplosa." });
            Context.Finish(GameEndReason.BombExploded);
        }
    }

    public override ActionResult StartHold(double nowMs)
    {
        if (ActiveChallenge is not { } challenge) return ActionResult.Fail("Nessuna prova in corso sulla bomba.");
        if (challenge.Method != BombChallengeMethod.HoldButton) return NotAvailable();
        _holdSinceMs ??= nowMs;
        Context.MarkChanged();
        return ActionResult.Success();
    }

    public override ActionResult StopHold(double nowMs)
    {
        if (_holdSinceMs == null) return ActionResult.Success();
        _holdSinceMs = null;
        Context.MarkChanged();
        return ActionResult.Success();
    }

    public override ActionResult CompleteMinigame(double nowMs)
    {
        if (ActiveChallenge is not { } challenge) return ActionResult.Fail("Nessuna prova in corso sulla bomba.");
        if (challenge.Method is BombChallengeMethod.HoldButton or BombChallengeMethod.None) return NotAvailable();
        bool arming = _status == BombStatus.Arming;
        CompleteChallenge(nowMs);
        return ActionResult.Success(arming ? "Bomba innescata!" : "Bomba disinnescata!");
    }

    private void CompleteChallenge(double nowMs)
    {
        if (_status == BombStatus.Arming) CompleteArming(nowMs);
        else if (_status == BombStatus.Armed) Defuse();
    }

    private void Defuse()
    {
        _status = BombStatus.Defused;
        _holdSinceMs = null;
        Context.Publish(new GameEventMessage { Kind = GameEventKinds.BombDefused, Text = "Bomba disinnescata!" });
        Context.Finish(GameEndReason.BombDefused);
    }

    public override GameSecrets GetSecrets() => new() { BombArmCode = _armCode };

    /// <summary>Senza NFC il codice di innesco compare sui telefoni della squadra attaccante.</summary>
    public override void FillPrivateInfo(Device device, PrivateInfoMessage info)
    {
        if (_armCode != null && _status == BombStatus.Idle && device.TeamId == AttackerTeamId)
            info.BombArmCode = _armCode;
    }

    public override void FillSnapshot(GameSnapshotDto snapshot, double nowMs)
    {
        snapshot.Bomb = new BombStateDto
        {
            Status = _status,
            AttackerTeamId = AttackerTeamId,
            ArmedByTeamId = _armedBy,
            ExplodeAtMs = _explodeAtMs,
            HoldSinceMs = _holdSinceMs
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
