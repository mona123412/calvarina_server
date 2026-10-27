using Calvarina.Contracts.Lobby;

namespace Calvarina.Contracts.Realtime.Messages;

public class CardsUploadMessage
{
    public string RequestId { get; set; } = "";
    public List<CardDto> Cards { get; set; } = new();
}
