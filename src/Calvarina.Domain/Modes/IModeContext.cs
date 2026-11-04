using Calvarina.Contracts.Enums;
using Calvarina.Contracts.Realtime.Messages;
using Calvarina.Contracts.Settings;
using Calvarina.Domain.Cards;
using Calvarina.Domain.Devices;
using Calvarina.Domain.Teams;

namespace Calvarina.Domain.Modes;

/// <summary>
/// Ciò che una modalità può vedere e chiedere al motore. Le modalità non toccano mai
/// direttamente fasi o timer: chiedono al motore tramite questi metodi.
/// </summary>
public interface IModeContext
{
    GameSettingsDto Settings { get; }
    IReadOnlyList<Team> Participants { get; }
    /// <summary>Telefoni delle squadre in partita (anche quelli momentaneamente scollegati).</summary>
    IEnumerable<Device> ParticipantDevices { get; }
    CardCatalog Cards { get; }

    /// <summary>Termina la partita con il motivo indicato.</summary>
    void Finish(GameEndReason reason);

    /// <summary>Ferma il round e torna al pre-game (il tempo residuo resta quello di adesso).</summary>
    void StopRound();

    /// <summary>Il tempo di gioco smette di contare (da ora decide la modalità quando finire).</summary>
    void SuspendGameClock();

    /// <summary>Notifica un evento a tutti (suoni, messaggi a schermo).</summary>
    void Publish(GameEventMessage evt);

    /// <summary>Segnala che lo stato pubblico è cambiato.</summary>
    void MarkChanged();
}
