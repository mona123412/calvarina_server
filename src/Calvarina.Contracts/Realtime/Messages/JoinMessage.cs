namespace Calvarina.Contracts.Realtime.Messages;

public class JoinMessage
{
    public string Name { get; set; } = "";
    public int TeamId { get; set; }
    /// <summary>Gettone ricevuto in un ingresso precedente: permette di riprendere il proprio posto dopo una disconnessione.</summary>
    public string? ResumeToken { get; set; }
}
