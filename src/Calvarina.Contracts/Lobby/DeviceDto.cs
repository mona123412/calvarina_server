namespace Calvarina.Contracts.Lobby;

/// <summary>Telefono collegato al server, così come lo vedono tutti.</summary>
public class DeviceDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int TeamId { get; set; }
    public bool Connected { get; set; }
    public bool Ready { get; set; }
    /// <summary>Versione dell'elenco carte che il telefono ha confermato di avere.</summary>
    public int CardsVersion { get; set; }
    public int Deaths { get; set; }
    public int Captures { get; set; }
}
