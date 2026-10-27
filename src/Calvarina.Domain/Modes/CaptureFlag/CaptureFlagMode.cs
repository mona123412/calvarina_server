using Calvarina.Contracts.Enums;
using Calvarina.Contracts.Realtime;
using Calvarina.Contracts.Realtime.Messages;
using Calvarina.Contracts.State;
using Calvarina.Domain.Devices;

namespace Calvarina.Domain.Modes.CaptureFlag;

/// <summary>Cattura bandiera: delega le regole al tipo di bandiera scelto.</summary>
public sealed class CaptureFlagMode : GameModeBase
{
    private FlagBoard _board = new();
    private readonly IFlagRules _rules;

    public CaptureFlagMode(IModeContext context) : base(context)
    {
        _rules = context.Settings.CaptureFlag.FlagType switch
        {
            FlagType.Dynamic => new DynamicFlagRules(),
            FlagType.Scattered => new ScatteredFlagRules(),
            _ => new StaticFlagRules()
        };
    }

    public override GameMode Kind => GameMode.CaptureFlag;

    private bool UseNfc => Context.Settings.CaptureFlag.UseNfc;
    private bool Scattered => Context.Settings.CaptureFlag.FlagType == FlagType.Scattered;

    public override bool RequiresTeamCheckIn => UseNfc && !Scattered;
    public override bool RequiresCards => UseNfc;

    public override string? ValidateStart()
    {
        if (!UseNfc) return null;
        var cards = Context.Cards.All;
        if (Scattered)
            return cards.Any(c => c.TeamId == null)
                ? null
                : "Sparsa con NFC: registra almeno una carta neutra (senza squadra) da usare come bandiera.";

        var missing = Context.Participants.Where(t => !cards.Any(c => c.TeamId == t.Id)).Select(t => t.Name).ToList();
        return missing.Count == 0
            ? null
            : "Ogni squadra deve avere almeno una carta assegnata. Mancano: " + string.Join(", ", missing);
    }

    public override void Initialize() =>
        _board = FlagBoard.Build(Context.Settings.CaptureFlag, Context.Participants, Context.Cards, Context.Secrets);

    public override void OnRoundStarted(double nowMs) => _rules.OnRoundStarted(_board);

    public override bool IsTeamCard(int teamId, string uid) =>
        _board.FindByCard(uid) is { } flag && flag.OriginalTeamId == teamId;

    public override ScanResultMessage ScanFlag(Device device, string? uid, string? code, double nowMs)
    {
        Flag? flag;
        if (UseNfc)
        {
            if (Context.Cards.Find(uid) == null)
                return Scan(MessageTypes.FlagScan, ScanOutcome.NotRegistered, "Carta non registrata: non è valida.");
            flag = _board.FindByCard(uid);
            if (flag == null)
                return Scan(MessageTypes.FlagScan, ScanOutcome.NotAFlag, "Questa carta non è una bandiera in questa partita.");
        }
        else
        {
            flag = _board.FindByCode(code);
            if (flag == null)
                return Scan(MessageTypes.FlagScan, ScanOutcome.InvalidCode, "Codice errato.");
        }

        var outcome = _rules.TryCapture(_board, flag, device.TeamId, out var message);
        if (outcome != ScanOutcome.Accepted)
            return Scan(MessageTypes.FlagScan, outcome, message);

        device.Captures++;
        var teamName = Context.Participants.FirstOrDefault(t => t.Id == device.TeamId)?.Name ?? "?";
        Context.Publish(new GameEventMessage
        {
            Kind = GameEventKinds.FlagCaptured,
            TeamId = device.TeamId,
            Text = $"{flag.Label} catturata dalla squadra {teamName} ({device.Name})"
        });
        Context.MarkChanged();
        _rules.AfterCapture(_board, Context);
        return Scan(MessageTypes.FlagScan, ScanOutcome.Accepted, message);
    }

    public override void FillSnapshot(GameSnapshotDto snapshot, double nowMs)
    {
        snapshot.Flags = new FlagStateDto
        {
            Flags = _board.Flags.Select(f => new FlagStatusDto
            {
                Id = f.Id,
                Label = f.Label,
                OwnerTeamId = f.OwnerTeamId,
                OriginalTeamId = f.OriginalTeamId,
                Locked = f.Locked
            }).ToList(),
            Scores = Context.Participants.ToDictionary(t => t.Id, t => (int)_rules.Score(_board, t.Id))
        };
    }

    public override ModeOutcome ComputeOutcome(GameEndReason reason, double nowMs) => new()
    {
        Scores = Context.Participants.ToDictionary(t => t.Id, t => _rules.Score(_board, t.Id)),
        ScoreLabel = "Bandiere"
    };
}
