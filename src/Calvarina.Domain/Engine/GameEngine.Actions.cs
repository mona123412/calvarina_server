using Calvarina.Contracts.Enums;
using Calvarina.Contracts.Realtime;
using Calvarina.Contracts.Realtime.Messages;
using Calvarina.Domain.Common;

namespace Calvarina.Domain.Engine;

/// <summary>Azioni di gioco inviate da telefoni e pagina game.</summary>
public sealed partial class GameEngine
{
    private bool PrepareAction(out double now)
    {
        now = _clock.NowMs;
        AdvanceTime(now);
        return Phase == GamePhase.InGame && _mode != null;
    }

    private static ScanResultMessage NotInGame(string action) =>
        new() { Action = action, Outcome = ScanOutcome.NotAllowedNow, Message = "La partita non è in corso." };

    public ActionResult ReportDeath(int deviceId) => Run(() =>
    {
        if (!PrepareAction(out _)) return ActionResult.Fail("La partita non è in corso.");
        var d = _devices.Get(deviceId);
        return d == null ? ActionResult.Fail("Dispositivo sconosciuto.") : _mode!.ReportDeath(d);
    });

    public ScanResultMessage ScanFlag(int deviceId, string? uid, string? code) => Run(() =>
    {
        if (!PrepareAction(out var now)) return NotInGame(MessageTypes.FlagScan);
        var d = _devices.Get(deviceId);
        return d == null ? NotInGame(MessageTypes.FlagScan) : _mode!.ScanFlag(d, uid, code, now);
    });

    public ScanResultMessage ArmBombFromDevice(int deviceId, string? uid) => Run(() =>
    {
        if (!PrepareAction(out var now)) return NotInGame(MessageTypes.BombArmScan);
        var d = _devices.Get(deviceId);
        return d == null ? NotInGame(MessageTypes.BombArmScan) : _mode!.ArmBomb(d.TeamId, uid, null, now);
    });

    public ScanResultMessage ArmBombFromConsole(string? uid, string? code) => Run(() =>
        PrepareAction(out var now) ? _mode!.ArmBomb(null, uid, code, now) : NotInGame(MessageTypes.BombArmScan));

    public ActionResult ClaimDomination(int teamId) => Run(() =>
        PrepareAction(out var now) ? _mode!.ClaimDomination(teamId, now) : ActionResult.Fail("La partita non è in corso."));

    public ActionResult StartDefuseHold() => Run(() =>
        PrepareAction(out var now) ? _mode!.StartDefuseHold(now) : ActionResult.Fail("La partita non è in corso."));

    public ActionResult StopDefuseHold() => Run(() =>
        PrepareAction(out var now) ? _mode!.StopDefuseHold(now) : ActionResult.Success());

    public ActionResult CompleteMinigame() => Run(() =>
        PrepareAction(out var now) ? _mode!.CompleteMinigame(now) : ActionResult.Fail("La partita non è in corso."));
}
