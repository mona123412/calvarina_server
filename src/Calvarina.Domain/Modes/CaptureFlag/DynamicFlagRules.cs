using Calvarina.Contracts.Enums;

namespace Calvarina.Domain.Modes.CaptureFlag;

/// <summary>Dinamica: le bandiere si possono rubare all'infinito, si vince anche all'ultimo secondo.</summary>
public sealed class DynamicFlagRules : IFlagRules
{
    public ScanOutcome TryCapture(FlagBoard board, Flag flag, int teamId, out string message)
    {
        if (flag.OwnerTeamId == teamId) { message = $"{flag.Label} è già vostra."; return ScanOutcome.AlreadyOwned; }

        flag.OwnerTeamId = teamId;
        board.AddCapture(teamId);
        message = $"{flag.Label} catturata!";
        return ScanOutcome.Accepted;
    }

    public void AfterCapture(FlagBoard board, IModeContext context) { }

    public bool OnRoundStarted(FlagBoard board) => false;

    public double Score(FlagBoard board, int teamId) => board.OwnedBy(teamId);
}
