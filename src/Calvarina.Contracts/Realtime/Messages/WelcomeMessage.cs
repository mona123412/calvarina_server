namespace Calvarina.Contracts.Realtime.Messages;

public class WelcomeMessage
{
    public string ConnectionId { get; set; } = "";
    public double ServerNowMs { get; set; }
}
