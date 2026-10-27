using System.Net.WebSockets;
using System.Text;
using System.Threading.Channels;
using Calvarina.Contracts.Enums;
using Calvarina.Contracts.Realtime;

namespace Calvarina.Realtime;

/// <summary>
/// Una connessione WebSocket. I messaggi in uscita passano da una coda e un unico ciclo
/// di invio (WebSocket non permette invii concorrenti). Ogni elemento della coda è una
/// funzione che produce il testo al momento dell'invio: così i "pong" contengono l'ora esatta di spedizione.
/// </summary>
public sealed class RealtimeConnection
{
    private readonly WebSocket _socket;
    private readonly Channel<Func<string>> _outbox = Channel.CreateBounded<Func<string>>(
        new BoundedChannelOptions(512) { FullMode = BoundedChannelFullMode.DropOldest, SingleReader = true });

    public RealtimeConnection(WebSocket socket, string remoteAddress)
    {
        _socket = socket;
        RemoteAddress = remoteAddress;
    }

    public string Id { get; } = Guid.NewGuid().ToString("N");
    public string RemoteAddress { get; }
    public ClientRole? Role { get; set; }
    public string? Page { get; set; }
    /// <summary>Telefono entrato nel server con questo id (null finché non entra).</summary>
    public int? DeviceId { get; set; }

    public bool IsOpen => _socket.State == WebSocketState.Open;

    public void Send(string type, object? data) => _outbox.Writer.TryWrite(() => RealtimeJson.Serialize(type, data));

    public void SendLazy(Func<string> payloadFactory) => _outbox.Writer.TryWrite(payloadFactory);

    internal async Task RunSendLoopAsync(CancellationToken ct)
    {
        try
        {
            await foreach (var factory in _outbox.Reader.ReadAllAsync(ct))
            {
                if (_socket.State != WebSocketState.Open) break;
                var bytes = Encoding.UTF8.GetBytes(factory());
                await _socket.SendAsync(bytes, WebSocketMessageType.Text, true, ct);
            }
        }
        catch (OperationCanceledException) { }
        catch (WebSocketException) { }
    }

    internal void Complete() => _outbox.Writer.TryComplete();
}
