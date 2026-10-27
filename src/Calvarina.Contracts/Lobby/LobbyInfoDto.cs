using Calvarina.Contracts.State;

namespace Calvarina.Contracts.Lobby;

/// <summary>Risposta di GET /api/lobby: tutto ciò che serve prima di entrare nel server.</summary>
public class LobbyInfoDto
{
    public string ServerName { get; set; } = "Calvarina";
    public GameSnapshotDto Snapshot { get; set; } = new();
}
