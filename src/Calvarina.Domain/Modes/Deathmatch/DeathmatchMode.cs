using Calvarina.Contracts.Enums;
using Calvarina.Domain.Common;
using Calvarina.Domain.Devices;

namespace Calvarina.Domain.Modes.Deathmatch;

/// <summary>Ogni giocatore segna le proprie morti: vince la squadra che ne ha di meno.</summary>
public sealed class DeathmatchMode : GameModeBase
{
    private readonly Dictionary<int, int> _teamDeaths = new();

    public DeathmatchMode(IModeContext context) : base(context) { }

    public override GameMode Kind => GameMode.Deathmatch;

    public override ActionResult ReportDeath(Device device)
    {
        device.Deaths++;
        _teamDeaths[device.TeamId] = _teamDeaths.GetValueOrDefault(device.TeamId) + 1;
        Context.MarkChanged();
        return ActionResult.Success($"Morte registrata ({device.Deaths}).");
    }

    public override ModeOutcome ComputeOutcome(GameEndReason reason, double nowMs) => new()
    {
        Scores = Context.Participants.ToDictionary(t => t.Id, t => (double)_teamDeaths.GetValueOrDefault(t.Id)),
        ScoreLabel = "Morti",
        LowerIsBetter = true
    };
}
