using Calvarina.Contracts.Enums;
using Calvarina.Contracts.Realtime;
using Calvarina.Contracts.Realtime.Messages;
using Calvarina.Contracts.Results;
using Calvarina.Data.Stores;
using Calvarina.Domain.Engine;
using Calvarina.NfcReader;
using Calvarina.Realtime;
using Calvarina.Security.Sessions;
using Microsoft.Extensions.Logging;

namespace Calvarina.Server.Api.Services;

/// <summary>
/// Collega gli eventi del motore al resto del server: notifiche ai client, salvataggio dei
/// risultati, invio delle carte all'avvio e innesco della bomba dal lettore USB.
/// </summary>
public sealed class GameEventRelay
{
    private readonly GameEngine _engine;
    private readonly RealtimeBroadcaster _broadcaster;
    private readonly ConnectionRegistry _registry;
    private readonly GameHistoryStore _history;
    private readonly CardDistributionService _cards;
    private readonly ConsoleTicketStore _tickets;
    private readonly INfcReaderService _reader;
    private readonly ILogger<GameEventRelay> _logger;

    public GameEventRelay(GameEngine engine, RealtimeBroadcaster broadcaster, ConnectionRegistry registry,
        GameHistoryStore history, CardDistributionService cards, ConsoleTicketStore tickets,
        INfcReaderService reader, ILogger<GameEventRelay> logger)
    {
        _engine = engine;
        _broadcaster = broadcaster;
        _registry = registry;
        _history = history;
        _cards = cards;
        _tickets = tickets;
        _reader = reader;
        _logger = logger;
    }

    public void Attach()
    {
        _engine.GameEventRaised += evt => _broadcaster.ToAll(MessageTypes.GameEvent, evt);
        _engine.DeviceKicked += OnDeviceKicked;
        _engine.GameFinished += result => _ = SaveResultAsync(result);
        _engine.GameStarted += OnGameStarted;
        _reader.CardRead += OnServerReaderCard;
    }

    private void OnDeviceKicked(int deviceId, string reason)
    {
        _broadcaster.ToDevice(deviceId, MessageTypes.Kicked, new KickedMessage { Reason = reason });
        foreach (var connection in _registry.ForDevice(deviceId).ToList())
            connection.DeviceId = null;
    }

    private void OnGameStarted()
    {
        _tickets.PurgeExcept(_engine.GameId);
        // Prima di iniziare ogni telefono deve sapere quali carte sono valide e di chi sono.
        _cards.PushToAll();
    }

    private async Task SaveResultAsync(GameResultDto result)
    {
        try { await _history.SaveAsync(result); }
        catch (Exception ex) { _logger.LogError(ex, "Impossibile salvare il risultato della partita {GameId}", result.GameId); }
    }

    /// <summary>Carta appoggiata al lettore del server durante una partita "bomba": tentativo di innesco.</summary>
    private void OnServerReaderCard(string uid)
    {
        if (_engine.Phase != GamePhase.InGame || _engine.GetActiveSettings().Mode != GameMode.Bomb) return;
        var result = _engine.ArmBombFromConsole(uid, null);
        _broadcaster.ToRole(ClientRole.Web, MessageTypes.Notice, new NoticeMessage
        {
            Level = result.Outcome == ScanOutcome.Accepted ? NoticeLevel.Success : NoticeLevel.Warning,
            Text = result.Message
        });
    }
}
