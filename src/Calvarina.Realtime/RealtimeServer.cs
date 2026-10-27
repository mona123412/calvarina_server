using System.Net.WebSockets;
using System.Text;
using Calvarina.Contracts.Realtime;
using Calvarina.Contracts.Realtime.Messages;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Calvarina.Realtime;

/// <summary>Accetta le connessioni WebSocket e ne gestisce il ciclo di ricezione.</summary>
public sealed class RealtimeServer
{
    private const int MaxMessageBytes = 256 * 1024;
    private readonly ConnectionRegistry _registry;
    private readonly IRealtimeMessageHandler _handler;
    private readonly IRealtimeClock _clock;
    private readonly ILogger<RealtimeServer> _logger;

    public RealtimeServer(ConnectionRegistry registry, IRealtimeMessageHandler handler, IRealtimeClock clock, ILogger<RealtimeServer> logger)
    {
        _registry = registry;
        _handler = handler;
        _clock = clock;
        _logger = logger;
    }

    public async Task HandleAsync(HttpContext context)
    {
        if (!context.WebSockets.IsWebSocketRequest)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        using var socket = await context.WebSockets.AcceptWebSocketAsync(
            new WebSocketAcceptContext { KeepAliveInterval = TimeSpan.FromSeconds(10) });
        var connection = new RealtimeConnection(socket, context.Connection.RemoteIpAddress?.ToString() ?? "?");
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);

        _registry.Add(connection);
        var sendLoop = connection.RunSendLoopAsync(cts.Token);
        connection.Send(MessageTypes.Welcome, new WelcomeMessage { ConnectionId = connection.Id, ServerNowMs = _clock.NowMs });

        try
        {
            await _handler.OnConnectedAsync(connection);
            await ReceiveLoopAsync(socket, connection, cts.Token);
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException)
        {
            // disconnessione normale (rete persa, app chiusa...)
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore sulla connessione {Id}", connection.Id);
        }
        finally
        {
            _registry.Remove(connection);
            connection.Complete();
            await _handler.OnDisconnectedAsync(connection);
            cts.Cancel();
            await sendLoop;
            if (socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
            {
                try { await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None); }
                catch (WebSocketException) { }
            }
        }
    }

    private async Task ReceiveLoopAsync(WebSocket socket, RealtimeConnection connection, CancellationToken ct)
    {
        var buffer = new byte[16 * 1024];
        using var message = new MemoryStream();

        while (socket.State == WebSocketState.Open && !ct.IsCancellationRequested)
        {
            var result = await socket.ReceiveAsync(buffer, ct);
            if (result.MessageType == WebSocketMessageType.Close) break;

            message.Write(buffer, 0, result.Count);
            if (message.Length > MaxMessageBytes) break;
            if (!result.EndOfMessage) continue;

            // T1: istante di ricezione, preso il prima possibile per la sincronizzazione orologio.
            double receivedAt = _clock.NowMs;
            var text = Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length);
            message.SetLength(0);

            var envelope = RealtimeJson.Parse(text);
            if (envelope == null || string.IsNullOrEmpty(envelope.Type)) continue;

            if (envelope.Type == MessageTypes.TimePing)
            {
                ReplyToPing(connection, envelope, receivedAt);
                continue;
            }

            await _handler.OnMessageAsync(connection, envelope);
        }
    }

    private void ReplyToPing(RealtimeConnection connection, RealtimeEnvelope envelope, double receivedAt)
    {
        var ping = RealtimeJson.Read<TimePingMessage>(envelope);
        if (ping == null) return;
        // T2 viene calcolato nel ciclo di invio, un istante prima di scrivere sul socket.
        connection.SendLazy(() => RealtimeJson.Serialize(MessageTypes.TimePong,
            new TimePongMessage { T0 = ping.T0, T1 = receivedAt, T2 = _clock.NowMs }));
    }
}
