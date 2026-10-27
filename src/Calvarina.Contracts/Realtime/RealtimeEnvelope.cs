using System.Text.Json;

namespace Calvarina.Contracts.Realtime;

/// <summary>Busta di ogni messaggio WebSocket: { "type": "...", "data": { ... } }.</summary>
public class RealtimeEnvelope
{
    public string Type { get; set; } = "";
    public JsonElement? Data { get; set; }
}
