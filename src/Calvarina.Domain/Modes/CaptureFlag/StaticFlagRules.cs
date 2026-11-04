using Calvarina.Contracts.Enums;

namespace Calvarina.Domain.Modes.CaptureFlag;

/// <summary>Statica: una bandiera rubata diventa della squadra che l'ha presa e non si può più riprendere.</summary>
public sealed class StaticFlagRules : IFlagRules
{
    public ScanOutcome TryCapture(FlagBoard board, Flag flag, int teamId, out string message)
    {
        if (flag.OwnerTeamId == teamId) { message = $"{flag.Label} è già vostra."; return ScanOutcome.AlreadyOwned; }
        if (flag.Locked) { message = $"{flag.Label} è già stata catturata e non si può riprendere."; return ScanOutcome.AlreadyCaptured; }

        flag.OwnerTeamId = teamId;
        flag.Locked = true;
        board.AddCapture(teamId);
        message = $"{flag.Label} catturata!";
        return ScanOutcome.Accepted;
    }

    public void AfterCapture(FlagBoard board, IModeContext context)
    {
        if (context.Settings.CaptureFlag.EndWhenAllCaptured && board.Flags.All(f => f.Locked))
            context.Finish(GameEndReason.AllFlagsCaptured);
    }

    public bool OnRoundStarted(FlagBoard board) => false;

    public double Score(FlagBoard board, int teamId) => board.OwnedBy(teamId);
}
