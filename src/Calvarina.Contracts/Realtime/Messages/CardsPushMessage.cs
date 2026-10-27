using Calvarina.Contracts.Lobby;

namespace Calvarina.Contracts.Realtime.Messages;

/// <summary>Elenco completo delle carte accettate, inviato a tutti i telefoni.</summary>
public class CardsPushMessage
{
    public int Version { get; set; }
    public List<CardDto> Cards { get; set; } = new();
}
