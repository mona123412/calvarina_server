namespace Calvarina.Domain.Devices;

/// <summary>Telefono entrato nel server.</summary>
public sealed class Device
{
    public int Id { get; init; }
    public string Name { get; set; } = "";
    public int TeamId { get; set; }
    /// <summary>Segreto che permette al telefono di riprendere il suo posto dopo una disconnessione.</summary>
    public string ResumeToken { get; init; } = "";

    public bool Connected { get; set; } = true;
    public double? DisconnectedAtMs { get; set; }
    public bool Ready { get; set; }
    public int CardsVersion { get; set; }

    public int Deaths { get; set; }
    public int Captures { get; set; }

    public void ResetForNewGame()
    {
        Ready = false;
        Deaths = 0;
        Captures = 0;
    }
}
