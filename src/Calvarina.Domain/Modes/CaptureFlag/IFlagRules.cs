using Calvarina.Contracts.Enums;

namespace Calvarina.Domain.Modes.CaptureFlag;

/// <summary>Regole specifiche di un tipo di bandiera (statica, dinamica, sparsa).</summary>
public interface IFlagRules
{
    /// <summary>Tenta la cattura: se l'esito è Accepted la bandiera è già stata aggiornata.</summary>
    ScanOutcome TryCapture(FlagBoard board, Flag flag, int teamId, out string message);

    /// <summary>Dopo una cattura: decide se fermare il round o terminare la partita.</summary>
    void AfterCapture(FlagBoard board, IModeContext context);

    /// <summary>Inizio (o ripresa) del round. Restituisce true se le bandiere sono state rimesse in gioco.</summary>
    bool OnRoundStarted(FlagBoard board);

    double Score(FlagBoard board, int teamId);
}
