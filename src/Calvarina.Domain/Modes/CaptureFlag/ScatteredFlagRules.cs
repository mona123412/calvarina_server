using Calvarina.Contracts.Enums;

namespace Calvarina.Domain.Modes.CaptureFlag;

/// <summary>
/// Sparsa: bandiere neutre nascoste per la mappa, chi le porta in base fa punto.
/// Opzioni: stop a ogni cattura (con o senza reset delle bandiere) oppure fine quando sono finite.
/// </summary>
public sealed class ScatteredFlagRules : IFlagRules
{
    private bool _resetPending;

    public ScanOutcome TryCapture(FlagBoard board, Flag flag, int teamId, out string message)
    {
        if (flag.Locked) { message = $"{flag.Label} è già stata presa."; return ScanOutcome.AlreadyCaptured; }

        flag.OwnerTeamId = teamId;
        flag.Locked = true;
        board.AddCapture(teamId);
        message = $"{flag.Label} presa: +1 punto!";
        return ScanOutcome.Accepted;
    }

    public void AfterCapture(FlagBoard board, IModeContext context)
    {
        var s = context.Settings.CaptureFlag;
        bool noneLeft = board.Flags.All(f => f.Locked);

        if (s.StopOnCapture)
        {
            if (!s.ResetFlagsOnStop && noneLeft)
            {
                context.Finish(GameEndReason.AllFlagsCaptured);
                return;
            }
            _resetPending = s.ResetFlagsOnStop;
            context.StopRound();
            return;
        }

        if (s.EndWhenAllCaptured && noneLeft)
            context.Finish(GameEndReason.AllFlagsCaptured);
    }

    public void OnRoundStarted(FlagBoard board)
    {
        if (!_resetPending) return;
        foreach (var f in board.Flags)
        {
            f.Locked = false;
            f.OwnerTeamId = null;
        }
        _resetPending = false;
    }

    public double Score(FlagBoard board, int teamId) => board.CapturesOf(teamId);
}
