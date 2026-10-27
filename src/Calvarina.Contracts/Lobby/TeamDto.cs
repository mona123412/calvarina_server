namespace Calvarina.Contracts.Lobby;

public class TeamDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    /// <summary>Colore esadecimale, es. "#ef4444".</summary>
    public string Color { get; set; } = "";
}
