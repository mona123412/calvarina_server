using System.Collections.Concurrent;
using Calvarina.Contracts.Lobby;
using Calvarina.Contracts.Realtime;
using Calvarina.Contracts.Realtime.Messages;
using Calvarina.Domain.Engine;
using Calvarina.Realtime;

namespace Calvarina.Server.Api.Services;

/// <summary>
/// Scambio di carte con i telefoni: invio dell'elenco accettato a tutti e richiesta
/// delle carte salvate nelle impostazioni di un telefono specifico.
/// </summary>
public sealed class CardDistributionService
{
    private readonly GameEngine _engine;
    private readonly RealtimeBroadcaster _broadcaster;
    private readonly ConnectionRegistry _registry;
    private readonly ConcurrentDictionary<string, TaskCompletionSource<List<CardDto>>> _pending = new();

    public CardDistributionService(GameEngine engine, RealtimeBroadcaster broadcaster, ConnectionRegistry registry)
    {
        _engine = engine;
        _broadcaster = broadcaster;
        _registry = registry;
    }

    public int PushToAll()
    {
        _broadcaster.ToJoinedDevices(MessageTypes.CardsPush, BuildMessage());
        return _registry.All.Count(c => c.DeviceId != null);
    }

    public void SendTo(RealtimeConnection connection) => connection.Send(MessageTypes.CardsPush, BuildMessage());

    public async Task<List<CardDto>?> RequestFromDeviceAsync(int deviceId, TimeSpan timeout)
    {
        if (!_registry.ForDevice(deviceId).Any()) return null;

        var requestId = Guid.NewGuid().ToString("N");
        var tcs = new TaskCompletionSource<List<CardDto>>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending[requestId] = tcs;
        try
        {
            _broadcaster.ToDevice(deviceId, MessageTypes.CardsRequest, new CardsRequestMessage { RequestId = requestId });
            return await tcs.Task.WaitAsync(timeout);
        }
        catch (TimeoutException)
        {
            return null;
        }
        finally
        {
            _pending.TryRemove(requestId, out _);
        }
    }

    public void Complete(string requestId, List<CardDto> cards)
    {
        if (_pending.TryGetValue(requestId, out var tcs)) tcs.TrySetResult(cards);
    }

    private CardsPushMessage BuildMessage()
    {
        var (version, cards) = _engine.GetCards();
        return new CardsPushMessage
        {
            Version = version,
            Cards = cards.Select(c => new CardDto { Uid = c.Uid, Label = c.Label, TeamId = c.TeamId }).ToList()
        };
    }
}
