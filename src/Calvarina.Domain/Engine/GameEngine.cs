using Calvarina.Contracts.Enums;
using Calvarina.Contracts.Realtime.Messages;
using Calvarina.Contracts.Results;
using Calvarina.Contracts.Settings;
using Calvarina.Domain.Cards;
using Calvarina.Domain.Devices;
using Calvarina.Domain.Modes;
using Calvarina.Domain.Teams;
using Calvarina.Domain.Time;

namespace Calvarina.Domain.Engine;

/// <summary>
/// Cuore del server: unica fonte di verità sullo stato della partita.
///
/// Tutte le operazioni pubbliche passano da <see cref="Run{T}"/>, che le serializza con un lock
/// e solo dopo averlo rilasciato notifica gli eventi (così chi li ascolta può richiamare il motore).
/// La classe è divisa in più file "partial" per argomento: configurazione, dispositivi,
/// ciclo di vita della partita, azioni di gioco e snapshot.
/// </summary>
public sealed partial class GameEngine
{
    private readonly object _gate = new();
    private readonly IGameClock _clock;
    private readonly DeviceRegistry _devices = new();
    private readonly CardCatalog _cards = new();
    private readonly GameTimer _timer = new();
    private readonly HashSet<int> _checkedInTeams = new();
    private readonly List<Action> _outbox = new();
    private readonly ModeContext _modeContext;
    private bool _changed;

    private List<Team> _teams = new();
    private GameSettingsDto _settings = new();
    private GameSettingsDto _activeSettings = new();
    private List<Team> _participants = new();
    private GameModeBase? _mode;
    private GameSecrets _secrets = new();
    private double? _countdownStartAtMs;
    private GameResultDto? _lastResult;

    public GameEngine(IGameClock clock)
    {
        _clock = clock;
        _modeContext = new ModeContext(this);
    }

    /// <summary>Lo stato pubblico è cambiato (va inviato un nuovo snapshot).</summary>
    public event Action? StateChanged;
    /// <summary>Partita conclusa: risultato da salvare.</summary>
    public event Action<GameResultDto>? GameFinished;
    /// <summary>Un dispositivo è stato espulso (id, motivo).</summary>
    public event Action<int, string>? DeviceKicked;
    /// <summary>Evento di gioco da notificare a tutti.</summary>
    public event Action<GameEventMessage>? GameEventRaised;
    /// <summary>La partita è stata avviata (fase pre-game).</summary>
    public event Action? GameStarted;

    public GamePhase Phase { get; private set; } = GamePhase.Lobby;
    public int GameId { get; private set; }

    private bool IsGameActive => Phase is GamePhase.PreGame or GamePhase.Countdown or GamePhase.InGame;

    private bool IsParticipant(int teamId) => _participants.Any(t => t.Id == teamId);

    /// <summary>Da chiamare periodicamente (ogni ~50 ms): fa scattare inizio, fine e timer della bomba.</summary>
    public void Tick() => Run(() => AdvanceTime(_clock.NowMs));

    private void AdvanceTime(double now)
    {
        if (Phase == GamePhase.Countdown && _countdownStartAtMs is { } startAt && now >= startAt)
        {
            Phase = GamePhase.InGame;
            _countdownStartAtMs = null;
            // Il round parte all'istante esatto annunciato, non a quando il tick se ne accorge.
            _timer.Resume(startAt);
            _mode?.OnRoundStarted(startAt);
            MarkChanged();
        }

        if (Phase == GamePhase.InGame)
        {
            _mode?.OnTick(now);
            if (Phase == GamePhase.InGame && _timer.EndAtMs is { } endAt && now >= endAt)
                Finish(GameEndReason.TimeUp, valid: true);
        }

        if (Phase is GamePhase.Lobby or GamePhase.Results)
            PruneStaleDevices(now);
    }

    private void Finish(GameEndReason reason, bool valid)
    {
        if (!IsGameActive) return;
        var now = _clock.NowMs;
        _mode?.OnFinishing(now);
        _timer.Pause(now);

        var outcome = _mode?.ComputeOutcome(reason, now) ?? new ModeOutcome();
        var result = ResultBuilder.Build(GameId, _activeSettings.Mode, reason, valid, outcome,
            _participants, _devices.All, _timer.ElapsedMs(now));

        _lastResult = result;
        Phase = GamePhase.Results;
        _countdownStartAtMs = null;
        _devices.UnreadyAll();
        Enqueue(() => GameFinished?.Invoke(result));
        MarkChanged();
    }

    // ── Infrastruttura: lock + coda di eventi ──

    private T Run<T>(Func<T> body)
    {
        T result;
        List<Action>? pending = null;
        bool changed;
        lock (_gate)
        {
            result = body();
            if (_outbox.Count > 0)
            {
                pending = new List<Action>(_outbox);
                _outbox.Clear();
            }
            changed = _changed;
            _changed = false;
        }

        if (pending != null)
            foreach (var action in pending) action();
        if (changed) StateChanged?.Invoke();
        return result;
    }

    private void Run(Action body) => Run(() => { body(); return true; });

    private void Enqueue(Action action) => _outbox.Add(action);

    private void MarkChanged() => _changed = true;

    private void Publish(GameEventMessage evt) => Enqueue(() => GameEventRaised?.Invoke(evt));
}
