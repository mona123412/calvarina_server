using Calvarina.Contracts.Enums;
using Calvarina.Contracts.Realtime.Messages;
using Calvarina.Domain.Common;
using Calvarina.Domain.Modes;

namespace Calvarina.Domain.Engine;

/// <summary>Ciclo di vita: avvio, conto alla rovescia, annullamento, emergenza, fine, ritorno in lobby.</summary>
public sealed partial class GameEngine
{
    public ActionResult Start() => Run(() =>
    {
        if (Phase is not (GamePhase.Lobby or GamePhase.Results))
            return ActionResult.Fail("Una partita è già avviata.");

        var connected = _devices.Connected.ToList();
        var participants = _teams.Where(t => connected.Any(d => d.TeamId == t.Id)).ToList();
        if (participants.Count < GameRules.MinTeams)
            return ActionResult.Fail("Servono almeno 2 squadre con almeno un dispositivo collegato.");

        var previous = (_activeSettings, _participants, _secrets);
        _activeSettings = SettingsNormalizer.Normalize(_settings);
        _participants = participants;
        _secrets = new GameSecrets();

        var mode = GameModeFactory.Create(_activeSettings.Mode, _modeContext);
        var error = mode.ValidateStart();
        if (error != null)
        {
            (_activeSettings, _participants, _secrets) = previous;
            return ActionResult.Fail(error);
        }

        GameId++;
        _mode = mode;
        foreach (var d in _devices.All) d.ResetForNewGame();
        _checkedInTeams.Clear();
        _timer.Reset(_activeSettings.DurationMinutes * 60_000.0);
        _countdownStartAtMs = null;
        _lastResult = null;
        mode.Initialize();

        Phase = GamePhase.PreGame;
        Enqueue(() => GameStarted?.Invoke());
        MarkChanged();
        return ActionResult.Success("Partita avviata: in attesa che tutti siano pronti.");
    });

    /// <summary>
    /// Ferma il conto alla rovescia. Se la richiesta arriva quando la partita è già iniziata,
    /// diventa un arresto di emergenza.
    /// </summary>
    public ActionResult CancelCountdown(string requestedBy) => Run(() =>
    {
        AdvanceTime(_clock.NowMs);
        if (Phase == GamePhase.Countdown)
        {
            Phase = GamePhase.PreGame;
            _countdownStartAtMs = null;
            _devices.UnreadyAll();
            Publish(new GameEventMessage { Kind = GameEventKinds.CountdownCancelled, Text = $"Conto alla rovescia fermato da {requestedBy}." });
            MarkChanged();
            return ActionResult.Success("Conto alla rovescia fermato.");
        }
        if (Phase == GamePhase.InGame)
        {
            EmergencyStopCore(requestedBy);
            return ActionResult.Success("La partita era già iniziata: arresto di emergenza.");
        }
        return ActionResult.Fail("Nessun conto alla rovescia in corso.");
    });

    public ActionResult EmergencyStop(string requestedBy) => Run(() =>
    {
        if (!IsGameActive) return ActionResult.Fail("Nessuna partita in corso.");
        EmergencyStopCore(requestedBy);
        return ActionResult.Success("Arresto di emergenza eseguito.");
    });

    private void EmergencyStopCore(string requestedBy)
    {
        Publish(new GameEventMessage { Kind = GameEventKinds.EmergencyStop, Text = $"ARRESTO DI EMERGENZA ({requestedBy})" });
        Finish(GameEndReason.EmergencyStop, valid: false);
    }

    /// <summary>L'organizzatore termina la partita in corso (risultato valido).</summary>
    public ActionResult EndByAdmin() => Run(() =>
    {
        AdvanceTime(_clock.NowMs);
        if (Phase != GamePhase.InGame) return ActionResult.Fail("La partita non è in corso.");
        Finish(GameEndReason.AdminEnded, valid: true);
        return ActionResult.Success("Partita terminata.");
    });

    /// <summary>Annulla la partita avviata (o chiude i risultati) e torna alla lobby.</summary>
    public ActionResult ReturnToLobby() => Run(() =>
    {
        if (Phase == GamePhase.InGame) return ActionResult.Fail("Partita in corso: terminala prima di tornare alla lobby.");
        Phase = GamePhase.Lobby;
        _mode = null;
        _countdownStartAtMs = null;
        _checkedInTeams.Clear();
        _devices.UnreadyAll();
        MarkChanged();
        return ActionResult.Success();
    });

    private void StopRoundCore()
    {
        if (Phase != GamePhase.InGame) return;
        var now = _clock.NowMs;
        _timer.Pause(now);
        _mode?.OnRoundStopped(now);
        Phase = GamePhase.PreGame;
        _devices.UnreadyAll();
        Publish(new GameEventMessage { Kind = GameEventKinds.RoundStopped, Text = "Round fermato: tornate in base e preparatevi a ripartire." });
        MarkChanged();
    }
}
