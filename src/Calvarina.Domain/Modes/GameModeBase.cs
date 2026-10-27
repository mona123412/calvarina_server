using Calvarina.Contracts.Enums;
using Calvarina.Contracts.Realtime;
using Calvarina.Contracts.Realtime.Messages;
using Calvarina.Contracts.State;
using Calvarina.Domain.Common;
using Calvarina.Domain.Devices;

namespace Calvarina.Domain.Modes;

/// <summary>
/// Base di tutte le modalità. Ogni azione di gioco ha un'implementazione di default
/// "non disponibile": ciascuna modalità sovrascrive solo ciò che le serve.
/// </summary>
public abstract class GameModeBase
{
    protected GameModeBase(IModeContext context) => Context = context;

    protected IModeContext Context { get; }

    public abstract GameMode Kind { get; }

    /// <summary>Ogni squadra deve scansionare una propria carta prima di potersi dire pronta.</summary>
    public virtual bool RequiresTeamCheckIn => false;
    /// <summary>I telefoni devono avere l'elenco carte aggiornato prima di potersi dire pronti.</summary>
    public virtual bool RequiresCards => false;

    /// <summary>Controlli prima dell'avvio: null se tutto ok, altrimenti il motivo del rifiuto.</summary>
    public virtual string? ValidateStart() => null;

    /// <summary>Preparazione (bandiere, codici...). Chiamato una volta all'avvio della partita.</summary>
    public virtual void Initialize() { }

    public virtual void OnRoundStarted(double nowMs) { }
    public virtual void OnRoundStopped(double nowMs) { }
    public virtual void OnTick(double nowMs) { }
    public virtual void OnFinishing(double nowMs) { }

    public virtual ActionResult ReportDeath(Device device) => NotAvailable();
    public virtual ScanResultMessage ScanFlag(Device device, string? uid, string? code, double nowMs) =>
        Scan(MessageTypes.FlagScan, ScanOutcome.NotAllowedNow, "Azione non disponibile in questa modalità.");
    /// <summary>Innesco. <paramref name="teamId"/> null = innesco dalla pagina game (vale come squadra attaccante).</summary>
    public virtual ScanResultMessage ArmBomb(int? teamId, string? uid, string? code, double nowMs) =>
        Scan(MessageTypes.BombArmScan, ScanOutcome.NotAllowedNow, "Azione non disponibile in questa modalità.");
    public virtual ActionResult ClaimDomination(int teamId, double nowMs) => NotAvailable();
    public virtual ActionResult StartDefuseHold(double nowMs) => NotAvailable();
    public virtual ActionResult StopDefuseHold(double nowMs) => NotAvailable();
    public virtual ActionResult CompleteMinigame(double nowMs) => NotAvailable();

    /// <summary>Check-in pre-game: la carta è valida come carta della squadra indicata?</summary>
    public virtual bool IsTeamCard(int teamId, string uid) => false;

    public virtual void FillSnapshot(GameSnapshotDto snapshot, double nowMs) { }

    public abstract ModeOutcome ComputeOutcome(GameEndReason reason, double nowMs);

    protected static ActionResult NotAvailable() => ActionResult.Fail("Azione non disponibile in questa modalità.");

    protected static ScanResultMessage Scan(string action, ScanOutcome outcome, string message) =>
        new() { Action = action, Outcome = outcome, Message = message };
}
