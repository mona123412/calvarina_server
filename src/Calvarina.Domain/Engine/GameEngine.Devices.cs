using Calvarina.Contracts.Enums;
using Calvarina.Contracts.Realtime;
using Calvarina.Contracts.Realtime.Messages;
using Calvarina.Domain.Common;
using Calvarina.Domain.Devices;

namespace Calvarina.Domain.Engine;

/// <summary>Telefoni: ingresso, uscita, espulsione, carte, "pronto" e check-in squadra.</summary>
public sealed partial class GameEngine
{
    public JoinResult Join(string name, int teamId, string? resumeToken) => Run(() =>
    {
        name = (name ?? "").Trim();
        var existing = _devices.FindByResumeToken(resumeToken);

        if (existing != null)
        {
            // Rientro dopo una disconnessione: a partita avviata si riprende il proprio posto così com'era.
            if (!IsGameActive)
            {
                var error = ValidateIdentity(name, teamId, existing.Id);
                if (error != null) return JoinResult.Fail(error);
                existing.Name = name;
                existing.TeamId = teamId;
            }
            existing.Connected = true;
            existing.DisconnectedAtMs = null;
            MarkChanged();
            return JoinResult.Success(existing);
        }

        var validation = ValidateIdentity(name, teamId, null);
        if (validation != null) return JoinResult.Fail(validation);
        if (Phase is GamePhase.Countdown or GamePhase.InGame)
            return JoinResult.Fail("Partita in corso: attendi la fine per entrare.");
        if (Phase == GamePhase.PreGame && !IsParticipant(teamId))
            return JoinResult.Fail("Questa squadra non partecipa alla partita appena avviata.");

        var device = _devices.Add(name, teamId);
        if (Phase == GamePhase.PreGame) _mode?.OnDeviceAdded(device);
        MarkChanged();
        return JoinResult.Success(device);
    });

    private string? ValidateIdentity(string name, int teamId, int? deviceId)
    {
        if (name.Length == 0) return "Inserisci il nome del dispositivo.";
        if (name.Length > GameRules.MaxDeviceNameLength) return "Nome del dispositivo troppo lungo.";
        if (_teams.All(t => t.Id != teamId)) return "Scegli una squadra valida.";
        if (_devices.FindByName(name, deviceId) is { } taken) return $"Esiste già un dispositivo chiamato \"{taken.Name}\".";
        return null;
    }

    public bool IsNameAvailable(string name) => Run(() => !_devices.IsNameTaken((name ?? "").Trim()));

    public string? GetDeviceName(int deviceId) => Run(() => _devices.Get(deviceId)?.Name);

    public void MarkDisconnected(int deviceId) => Run(() =>
    {
        var d = _devices.Get(deviceId);
        if (d == null || !d.Connected) return;
        d.Connected = false;
        d.DisconnectedAtMs = _clock.NowMs;
        MarkChanged();
    });

    public void Leave(int deviceId) => Run(() =>
    {
        if (_devices.Remove(deviceId))
        {
            if (IsGameActive) _mode?.OnDeviceRemoved(deviceId);
            MarkChanged();
            TryBeginCountdown();
        }
    });

    public ActionResult Kick(int deviceId) => Run(() =>
    {
        if (!_devices.Remove(deviceId)) return ActionResult.Fail("Dispositivo non trovato.");
        if (IsGameActive) _mode?.OnDeviceRemoved(deviceId);
        Enqueue(() => DeviceKicked?.Invoke(deviceId, "Sei stato espulso dall'organizzatore."));
        MarkChanged();
        TryBeginCountdown();
        return ActionResult.Success("Dispositivo espulso.");
    });

    public void AckCards(int deviceId, int version) => Run(() =>
    {
        var d = _devices.Get(deviceId);
        if (d == null || d.CardsVersion == version) return;
        d.CardsVersion = version;
        MarkChanged();
    });

    public ActionResult SetReady(int deviceId, bool ready) => Run(() =>
    {
        var d = _devices.Get(deviceId);
        if (d == null) return ActionResult.Fail("Dispositivo sconosciuto.");
        if (Phase != GamePhase.PreGame) return ActionResult.Fail("Non è il momento di dichiararsi pronti.");
        if (!IsParticipant(d.TeamId)) return ActionResult.Fail("La tua squadra non partecipa a questa partita.");

        if (ready && _mode != null)
        {
            if (_mode.RequiresTeamCheckIn && !_checkedInTeams.Contains(d.TeamId))
                return ActionResult.Fail("La squadra deve prima scansionare la propria carta.");
            if (_mode.RequiresCards && d.CardsVersion != _cards.Version)
                return ActionResult.Fail("Elenco carte non aggiornato: attendi la ricezione delle carte dal server.");
        }

        d.Ready = ready;
        MarkChanged();
        TryBeginCountdown();
        return ActionResult.Success();
    });

    public ScanResultMessage TeamCheckIn(int deviceId, string? uid) => Run(() =>
    {
        const string action = MessageTypes.TeamCheckIn;
        var d = _devices.Get(deviceId);
        if (d == null || Phase != GamePhase.PreGame || _mode == null || !_mode.RequiresTeamCheckIn)
            return new ScanResultMessage { Action = action, Outcome = ScanOutcome.NotAllowedNow, Message = "Verifica carta non richiesta ora." };
        if (_cards.Find(uid) == null)
            return new ScanResultMessage { Action = action, Outcome = ScanOutcome.NotRegistered, Message = "Carta non registrata." };
        if (!_mode.IsTeamCard(d.TeamId, uid!))
            return new ScanResultMessage { Action = action, Outcome = ScanOutcome.WrongTeam, Message = "Questa carta non è della tua squadra." };

        _checkedInTeams.Add(d.TeamId);
        MarkChanged();
        return new ScanResultMessage { Action = action, Outcome = ScanOutcome.Accepted, Message = "Carta della squadra verificata!" };
    });

    private void TryBeginCountdown()
    {
        if (Phase != GamePhase.PreGame) return;
        var players = _devices.Connected.Where(d => IsParticipant(d.TeamId)).ToList();
        if (players.Count == 0 || players.Any(d => !d.Ready)) return;
        if (players.Select(d => d.TeamId).Distinct().Count() < GameRules.MinTeams) return;

        _countdownStartAtMs = _clock.NowMs + _activeSettings.CountdownSeconds * 1000.0;
        Phase = GamePhase.Countdown;
        MarkChanged();
    }

    private void PruneStaleDevices(double now)
    {
        var limit = GameRules.StaleDeviceTimeout.TotalMilliseconds;
        var stale = _devices.All.Where(d => !d.Connected && d.DisconnectedAtMs is { } at && now - at > limit)
            .Select(d => d.Id).ToList();
        foreach (var id in stale) _devices.Remove(id);
        if (stale.Count > 0) MarkChanged();
    }
}
