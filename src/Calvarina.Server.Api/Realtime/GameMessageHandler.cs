using Calvarina.Contracts.Enums;
using Calvarina.Contracts.Realtime;
using Calvarina.Contracts.Realtime.Messages;
using Calvarina.Domain.Common;
using Calvarina.Domain.Engine;
using Calvarina.Realtime;
using Calvarina.Server.Api.Services;

namespace Calvarina.Server.Api.Realtime;

/// <summary>Traduce i messaggi WebSocket dei client in operazioni sul motore di gioco.</summary>
public sealed class GameMessageHandler : IRealtimeMessageHandler
{
    private readonly GameEngine _engine;
    private readonly ConnectionRegistry _registry;
    private readonly SnapshotPublisher _snapshots;
    private readonly CardDistributionService _cards;

    public GameMessageHandler(GameEngine engine, ConnectionRegistry registry, SnapshotPublisher snapshots, CardDistributionService cards)
    {
        _engine = engine;
        _registry = registry;
        _snapshots = snapshots;
        _cards = cards;
    }

    public Task OnConnectedAsync(RealtimeConnection connection)
    {
        _snapshots.SendTo(connection);
        return Task.CompletedTask;
    }

    public Task OnDisconnectedAsync(RealtimeConnection connection)
    {
        if (connection.DeviceId is int id && !_registry.ForDevice(id).Any(c => c != connection))
            _engine.MarkDisconnected(id);
        return Task.CompletedTask;
    }

    public Task OnMessageAsync(RealtimeConnection c, RealtimeEnvelope e)
    {
        switch (e.Type)
        {
            case MessageTypes.Hello: OnHello(c, RealtimeJson.Read<HelloMessage>(e)); break;
            case MessageTypes.Join: OnJoin(c, RealtimeJson.Read<JoinMessage>(e)); break;
            case MessageTypes.Leave: OnLeave(c); break;
            case MessageTypes.CardsAck: WithDevice(c, id => _engine.AckCards(id, RealtimeJson.Read<CardsAckMessage>(e)?.Version ?? 0)); break;
            case MessageTypes.CardsUpload: OnCardsUpload(RealtimeJson.Read<CardsUploadMessage>(e)); break;
            case MessageTypes.SetReady: WithDevice(c, id => Reply(c, _engine.SetReady(id, RealtimeJson.Read<SetReadyMessage>(e)?.Ready ?? false))); break;
            case MessageTypes.TeamCheckIn: WithDevice(c, id => c.Send(MessageTypes.ScanResult, _engine.TeamCheckIn(id, RealtimeJson.Read<ScanMessage>(e)?.Uid))); break;
            case MessageTypes.CancelCountdown: WithDevice(c, id => Reply(c, _engine.CancelCountdown(DeviceLabel(id)))); break;
            case MessageTypes.EmergencyStop: WithDevice(c, id => Reply(c, _engine.EmergencyStop(DeviceLabel(id)))); break;
            case MessageTypes.ReportDeath: WithDevice(c, id => Reply(c, _engine.ReportDeath(id), notifySuccess: false)); break;
            case MessageTypes.FlagScan: OnScan(c, e, (id, scan) => _engine.ScanFlag(id, scan.Uid, scan.Code)); break;
            case MessageTypes.BombArmScan: OnScan(c, e, (id, scan) => _engine.ArmBombFromDevice(id, scan.Uid)); break;
        }
        return Task.CompletedTask;
    }

    private void OnHello(RealtimeConnection c, HelloMessage? hello)
    {
        if (hello == null) return;
        c.Role = hello.Role;
        c.Page = hello.Page;
        _snapshots.SendTo(c);
    }

    private void OnJoin(RealtimeConnection c, JoinMessage? join)
    {
        if (join == null) return;
        c.Role = ClientRole.Device;
        var result = _engine.Join(join.Name, join.TeamId, join.ResumeToken);
        if (!result.Ok || result.Device == null)
        {
            c.Send(MessageTypes.JoinRejected, new JoinRejectedMessage { Reason = result.Error });
            return;
        }

        c.DeviceId = result.Device.Id;
        c.Send(MessageTypes.Joined, new JoinedMessage
        {
            DeviceId = result.Device.Id,
            ResumeToken = result.Device.ResumeToken,
            Name = result.Device.Name,
            TeamId = result.Device.TeamId
        });
        _cards.SendTo(c);
        _snapshots.SendTo(c);
    }

    private void OnLeave(RealtimeConnection c)
    {
        if (c.DeviceId is not int id) return;
        c.DeviceId = null;
        _engine.Leave(id);
    }

    private void OnCardsUpload(CardsUploadMessage? upload)
    {
        if (upload != null) _cards.Complete(upload.RequestId, upload.Cards ?? new());
    }

    private void OnScan(RealtimeConnection c, RealtimeEnvelope e, Func<int, ScanMessage, ScanResultMessage> action)
    {
        var scan = RealtimeJson.Read<ScanMessage>(e) ?? new ScanMessage();
        WithDevice(c, id => c.Send(MessageTypes.ScanResult, action(id, scan)));
    }

    private void WithDevice(RealtimeConnection c, Action<int> action)
    {
        if (c.DeviceId is int id) action(id);
        else c.Send(MessageTypes.Notice, new NoticeMessage { Level = NoticeLevel.Error, Text = "Non sei entrato nel server." });
    }

    private string DeviceLabel(int deviceId) => _engine.GetDeviceName(deviceId) ?? $"dispositivo {deviceId}";

    private static void Reply(RealtimeConnection c, ActionResult result, bool notifySuccess = true)
    {
        if (result.Ok && (!notifySuccess || string.IsNullOrEmpty(result.Message))) return;
        c.Send(MessageTypes.Notice, new NoticeMessage
        {
            Level = result.Ok ? NoticeLevel.Success : NoticeLevel.Warning,
            Text = result.Message
        });
    }
}
