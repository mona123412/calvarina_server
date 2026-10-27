using Calvarina.Contracts.Enums;
using Calvarina.Contracts.Lobby;
using Calvarina.Contracts.Results;
using Calvarina.Contracts.Settings;

namespace Calvarina.Contracts.State;

/// <summary>
/// Fotografia completa e pubblica dello stato del server. Viene inviata a tutti i client
/// a ogni cambiamento: chi la riceve non deve fare altro che mostrarla.
/// </summary>
public class GameSnapshotDto
{
    /// <summary>Numero progressivo della partita (cambia a ogni avvio).</summary>
    public int GameId { get; set; }
    public GamePhase Phase { get; set; }
    /// <summary>Impostazioni attive (i dati riservati, es. il minigioco personalizzato, sono rimossi).</summary>
    public GameSettingsDto Settings { get; set; } = new();
    public List<TeamDto> Teams { get; set; } = new();
    public List<DeviceDto> Devices { get; set; } = new();
    public int CardsVersion { get; set; }
    /// <summary>Pre-game: la squadra deve prima scansionare una propria carta.</summary>
    public bool TeamCheckInRequired { get; set; }
    /// <summary>Pre-game: il telefono deve avere l'ultima versione delle carte per dirsi pronto.</summary>
    public bool CardsRequired { get; set; }
    public List<int> CheckedInTeamIds { get; set; } = new();

    public TimingDto Timing { get; set; } = new();
    public FlagStateDto? Flags { get; set; }
    public DominationStateDto? Domination { get; set; }
    public BombStateDto? Bomb { get; set; }
    public GameResultDto? Results { get; set; }

    /// <summary>Ora del server (ms monotoni) al momento della creazione della fotografia.</summary>
    public double ServerNowMs { get; set; }
}
