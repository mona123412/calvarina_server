namespace Calvarina.Contracts.Realtime.Messages;

public class JoinedMessage
{
    public int DeviceId { get; set; }
    public string ResumeToken { get; set; } = "";
    public string Name { get; set; } = "";
    public int TeamId { get; set; }
}
