using Calvarina.Contracts.Realtime;

namespace Calvarina.Realtime;

/// <summary>Chi riceve i messaggi dai client (implementato dal coordinatore di gioco).</summary>
public interface IRealtimeMessageHandler
{
    Task OnConnectedAsync(RealtimeConnection connection);
    Task OnMessageAsync(RealtimeConnection connection, RealtimeEnvelope envelope);
    Task OnDisconnectedAsync(RealtimeConnection connection);
}
