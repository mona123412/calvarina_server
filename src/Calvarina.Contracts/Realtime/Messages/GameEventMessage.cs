namespace Calvarina.Contracts.Realtime.Messages;

/// <summary>Evento puntuale di gioco da notificare a schermo/con un suono (es. bandiera catturata).</summary>
public class GameEventMessage
{
    /// <summary>Tipo evento: vedi <see cref="GameEventKinds"/>.</summary>
    public string Kind { get; set; } = "";
    public int? TeamId { get; set; }
    public string Text { get; set; } = "";
}
