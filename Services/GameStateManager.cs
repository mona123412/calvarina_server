using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using CalvarinaServer.Data;
using CalvarinaServer.Models;
using Microsoft.Extensions.Hosting;

namespace CalvarinaServer.Services;

public class Player
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Team { get; set; }
    public bool Ready { get; set; }
    public bool Connected { get; set; } = true;
    public DateTime LastHeartbeat { get; set; } = DateTime.UtcNow;
    public int Deaths { get; set; }
    public int Flags { get; set; }

    // Cattura bandiera: carte NFC (o codice) già usate da questo giocatore nel giro corrente.
    // Ogni carta può contare UNA volta per giocatore per giro (anti-cheat: no "1000 bandiere").
    public HashSet<string> UsedCards { get; } = new(StringComparer.OrdinalIgnoreCase);
}

public class Flag
{
    public int Id { get; set; }
    public int Team { get; set; }
    public string Uid { get; set; } = "";   // NFC (statica/dinamica)
    public string Code { get; set; } = "";  // non-NFC (statica)
    public int OwnerTeam { get; set; }
    public bool Locked { get; set; }        // statica: consegnata -> non ri-rubabile
}

public class FlagCaptureResult
{
    public bool Ok { get; set; }
    public string Reason { get; set; } = ""; // not_found | own_flag | locked
}

public class FlagAssignResult
{
    public bool Success { get; set; }
    public string Reason { get; set; } = "";
    public int Done { get; set; }
    public int Total { get; set; }
}

public class GameStateManager
{
    private readonly ConcurrentDictionary<int, Player> _players = new();
    private int _nextPlayerId = 1;
    private readonly object _lock = new();
    private readonly object _flagsLock = new();
    private readonly object _playerCardsLock = new();
    private readonly object _cardsLock = new();
    private readonly object _timerLock = new();

    // Game settings
    public string Status { get; private set; } = "lobby"; // lobby | preparing | countdown | in_game | paused | results
    public string Mode { get; set; } = "deathmatch";
    public int MaxPlayers { get; set; } = 16;
    public int TimeMinutes { get; set; } = 10;
    public bool Teams { get; set; } = true;
    public bool Joinable { get; set; } = true;
    public bool RequireReady { get; set; } = true;
    public bool RemotePause { get; set; } = false;

    // Cattura Bandiera settings
    public bool FlagUseNfc { get; set; } = true;
    public int FlagTarget { get; set; } = 1;
    public bool FlagStopOnCapture { get; set; }
    public bool FlagEndOnAll { get; set; } = true;
    public string FlagType { get; set; } = "sparsa"; // sparsa | statica | dinamica
    public bool FlagEndOnCapture { get; set; }      // statica: fine alla prima consegna

    // Da quali pagine aprire la pagina di gioco (dominio/bandiera) all'avvio
    public bool OpenPagesFromLobby { get; set; } = true;
    public bool OpenPagesFromDashboard { get; set; } = true;

    // Game runtime
    public int TimeLeftSec { get; private set; }
    public int Countdown { get; private set; }
    private DateTime? _gameStartTime;
    private DateTime? _countdownStartTime;
    private bool _countdownResume;
    private Timer? _gameTimer;
    private Timer? _heartbeatCheckTimer;
    private readonly IServiceProvider _serviceProvider;

    // Dominio / Bomba (server-as-device) state
    public int DominioTeam { get; private set; }
    private DateTime _dominioHeldSince;
    private readonly long[] _teamHeldSeconds = new long[5];

    public string BombDefuseCode { get; private set; } = "";
    public string EndReason { get; private set; } = "";
    private bool _endReasonSet;
    private readonly object _endReasonLock = new();
    private bool _bombDefused;
    private int _defuseTimeSec;
    private int _defuserTeam;

    // Cattura Bandiera runtime
    public string FlagCode { get; private set; } = "";
    private int _flagsCaptured;
    public int FlagsCaptured => _flagsCaptured;
    private bool _roundBoundaryBreak;
    private readonly List<Flag> _flags = new();
    private int _nextFlagId = 1;
    private readonly HashSet<int> _assignedTeams = new();

    // Carte NFC autorizzate (centralizzate sul server e distribuite ai telefoni)
    private readonly List<NfcCardDto> _authorizedCards = new();
    private readonly Dictionary<int, List<NfcCardDto>> _playerCards = new();
    private readonly string _cardsFilePath;
    private int _cardsVersion = 1;
    public int CardsVersion => _cardsVersion;
    public List<NfcCardDto> AuthorizedCards => _authorizedCards.Select(c => new NfcCardDto { Name = c.Name, Id = c.Id, Team = c.Team }).ToList();

    // Password management
    private string? _passwordHash;
    private string? _passwordSalt;
    private readonly string _passwordFilePath;
    private string? _adminToken;
    private readonly object _tokenLock = new();

    // Cards to push to phones (per-player pending push with version for retry)
    private readonly ConcurrentDictionary<int, PendingCardPush> _pendingCardPush = new();
    // Players from which to fetch cards
    private readonly ConcurrentDictionary<int, bool> _pendingCardFetch = new();

    private class PendingCardPush
    {
        public List<NfcCardDto> Cards { get; set; } = new();
        public int Version { get; set; }
        public int RetryCount { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public event Action? OnStateChanged;

    private void NotifyStateChanged()
    {
        // Fire event asynchronously to avoid blocking on subscribers
        _ = Task.Run(() => OnStateChanged?.Invoke());
    }

    private bool TrySetEndReason(string reason)
    {
        lock (_endReasonLock)
        {
            if (_endReasonSet) return false;
            _endReasonSet = true;
            EndReason = reason;
            return true;
        }
    }

    private void ResetEndReason()
    {
        lock (_endReasonLock)
        {
            _endReasonSet = false;
            EndReason = "";
        }
    }

    private static readonly TimeSpan HeartbeatTimeout = TimeSpan.FromSeconds(30);

    public static readonly string[] TeamNames = { "", "Rossa", "Blu", "Gialla", "Viola" };
    public static readonly string[] TeamColors = { "", "#ef4444", "#3b82f6", "#eab308", "#a855f7" };

    public GameStateManager(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
        _cardsFilePath = Path.Combine(AppContext.BaseDirectory, "authorized_cards.json");
        LoadCards();
        _passwordFilePath = Path.Combine(AppContext.BaseDirectory, "admin_password.txt");
        LoadPassword();
        _heartbeatCheckTimer = new Timer(CheckHeartbeats, null, TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(3));
    }

    // ── Team helpers ──

    public static int ActiveTeamCount(List<Player> players)
    {
        var teams = players.Select(p => p.Team).Where(t => t >= 1 && t <= 4).Distinct().ToList();
        return teams.Count;
    }

    private static string Normalize(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "";
        return new string(s.Where(c => !char.IsWhiteSpace(c)).ToArray()).ToLowerInvariant();
    }

    // ── Player Management ──

    public int AddPlayer(string name, int team)
    {
        lock (_lock)
        {
            if (Status != "lobby" || !Joinable || _players.Count >= MaxPlayers)
                return -1;

            var norm = Normalize(name);
            if (norm.Length == 0)
                return -1;

            // Duplicate name within the same team (case-insensitive, ignore spaces)
            bool duplicate = _players.Values.Any(p =>
                p.Team == team && Normalize(p.Name) == norm);
            if (duplicate)
                return -2;

            int id = Interlocked.Increment(ref _nextPlayerId);
            Volatile.Write(ref _nextPlayerId, id);

            if (Teams && team == 0)
            {
                team = 1;
                int best = int.MaxValue;
                for (int t = 1; t <= 4; t++)
                {
                    int cnt = _players.Values.Count(p => p.Team == t);
                    if (cnt < best) { best = cnt; team = t; }
                }
            }

            var player = new Player
            {
                Id = id,
                Name = name.Length > 15 ? name[..15] : name,
                Team = team,
                Connected = true,
                LastHeartbeat = DateTime.UtcNow
            };

            _players.TryAdd(id, player);
            NotifyStateChanged();
            return id;
        }
    }

    public string RegisterError(int code) => code switch
    {
        -1 => "Lobby non aperta o piena.",
        -2 => "Nome già usato in questa squadra.",
        _ => "Errore di registrazione."
    };

    public bool ToggleReady(int playerId)
    {
        if (!_players.TryGetValue(playerId, out var player))
            return false;

        // Allow toggle during: preparing, break, AND countdown (to cancel)
        if (Status == "preparing" || Status == "break" || Status == "countdown")
        {
            player.Ready = !player.Ready;
            NotifyStateChanged();

            // If ALL players unready during countdown -> cancel countdown
            if (Status == "countdown")
            {
                var allUnready = _players.Values.Where(p => p.Connected).All(p => !p.Ready);
                if (allUnready)
                {
                    CancelCountdown();
                    return true;
                }
            }

            if (AllReady())
            {
                if (Status == "preparing")
                {
                    if (RequireReady) StartCountdown();
                }
                else if (Status == "break")
                {
                    _countdownResume = true;
                    StartCountdown();
                }
            }
            return true;
        }
        return false;
    }

    private bool AllReady()
    {
        var active = _players.Values.Where(p => p.Connected).ToList();
        if (active.Count < 2) return false;
        return active.All(p => p.Ready);
    }

    public bool Heartbeat(int playerId)
    {
        if (_players.TryGetValue(playerId, out var player))
        {
            player.LastHeartbeat = DateTime.UtcNow;
            player.Connected = true;
            return true;
        }
        return false;
    }

    public bool RemovePlayer(int playerId)
    {
        if (_players.TryRemove(playerId, out _))
        {
            NotifyStateChanged();
            return true;
        }
        return false;
    }

    /// <summary>Registers a scoring event (death or flag) attributed to a player.</summary>
    public bool AddScore(int playerId, int amount, string flagUid = "")
    {
        if (!_players.TryGetValue(playerId, out var player))
            return false;

        // Reject scores if game has ended
        if (Status == "results" || Status == "lobby")
            return false;

        if (Mode == "deathmatch")
        {
            if (amount >= 0) player.Deaths += amount;
        }
        else if (Mode == "catturabandiera")
        {
            if (amount > 0)
            {
                if (FlagType == "sparsa")
                {
                    for (int i = 0; i < amount; i++)
                    {
                        if (IsCardAlreadyUsed(player, flagUid)) continue;
                        if (!string.IsNullOrEmpty(flagUid)) player.UsedCards.Add(flagUid);
                        RegisterFlagCapture(player);
                    }
                }
                else
                {
                    // Statica/Dinamica (NFC): la carta È la bandiera di una squadra.
                    if (string.IsNullOrEmpty(flagUid)) return false;
                    var res = CaptureFlag(player, flagUid, null);
                    return res.Ok;
                }
            }
        }
        else
        {
            player.Flags += amount;
        }
        NotifyStateChanged();
        return true;
    }

    // ── Cattura Bandiera ──

    private static bool IsCardAlreadyUsed(Player p, string flagUid)
        => !string.IsNullOrEmpty(flagUid) && p.UsedCards.Contains(flagUid);

    /// <summary>Resets the per-round "cards already used" sets (nuovo giro di bandiere).</summary>
    private void ResetRoundCards()
    {
        foreach (var p in _players.Values) p.UsedCards.Clear();
    }

    /// <summary>Counts a flag capture: +1 flag, then stops or ends the game if needed.</summary>
    private void RegisterFlagCapture(Player player)
    {
        player.Flags++;
        _flagsCaptured++;
        NotifyStateChanged();

        if (_flagsCaptured >= FlagTarget)
        {
            if (!FlagEndOnAll)
            {
                _roundBoundaryBreak = FlagStopOnCapture;
                RegenerateFlagCode();
                if (!_roundBoundaryBreak)
                {
                    _flagsCaptured = 0;
                    ResetRoundCards();
                }
            }
            else
            {
                if (Status == "in_game" || Status == "break")
                {
                    TrySetEndReason("all_flags");
                    EndGame();
                    return;
                }
            }
        }

        if (FlagStopOnCapture)
            StartFlagBreak();
    }

    /// <summary>Pauses the match so everyone can reposition and press ready again.</summary>
    public void StartFlagBreak()
    {
        if (Status != "in_game" || Mode != "catturabandiera") return;
        _gameTimer?.Change(Timeout.Infinite, Timeout.Infinite);
        Status = "break";
        foreach (var p in _players.Values)
        {
            p.Ready = false;
            p.Connected = true;
        }
        NotifyStateChanged();
    }

    /// <summary>All players ready again (dopo il countdown): il match riprende dal tempo residuo.</summary>
    public void ResumeFromFlagBreak()
    {
        if (Status != "break" && Status != "countdown") return;
        Status = "in_game";
        ResetRoundCards();
        if (_roundBoundaryBreak)
        {
            _flagsCaptured = 0;
            _roundBoundaryBreak = false;
        }
        StartGameTimer();
        NotifyStateChanged();
    }

    /// <summary>Phone submits the non-NFC flag code (sparsa = codice server, statica = codice della bandiera di una squadra).</summary>
    public FlagCodeSubmitResult SubmitFlagCode(int playerId, string code)
    {
        if (Status != "in_game" || Mode != "catturabandiera" || FlagUseNfc)
            return new FlagCodeSubmitResult { Success = false, Reason = "not_active" };

        if (!_players.TryGetValue(playerId, out var p))
            return new FlagCodeSubmitResult { Success = false, Reason = "unknown_player" };

        var trimmed = (code ?? "").Trim();

        if (FlagType == "sparsa")
        {
            if (string.IsNullOrEmpty(FlagCode))
                return new FlagCodeSubmitResult { Success = false, Reason = "not_active" };

            if (string.Equals(trimmed, FlagCode, StringComparison.OrdinalIgnoreCase))
            {
                if (IsCardAlreadyUsed(p, FlagCode))
                    return new FlagCodeSubmitResult { Success = false, Reason = "already_used" };

                p.UsedCards.Add(FlagCode);
                RegisterFlagCapture(p);
                return new FlagCodeSubmitResult { Success = true };
            }
            return new FlagCodeSubmitResult { Success = false, Reason = "wrong_code" };
        }

        // Statica senza NFC: il codice identifica la bandiera di una squadra.
        var res = CaptureFlag(p, null, trimmed);
        return res.Ok
            ? new FlagCodeSubmitResult { Success = true }
            : new FlagCodeSubmitResult { Success = false, Reason = res.Reason };
    }

    /// <summary>Statica/Dinamica: cattura una bandiera (NFC uid o codice per la statica senza NFC).</summary>
    private FlagCaptureResult CaptureFlag(Player player, string? uid, string? code)
    {
        if (Status != "in_game" || FlagType == "sparsa")
            return new FlagCaptureResult { Reason = "not_active" };

        Flag? f = null;
        lock (_flagsLock)
        {
            if (!string.IsNullOrEmpty(uid))
                f = _flags.FirstOrDefault(x => string.Equals(x.Uid, uid, StringComparison.OrdinalIgnoreCase));
            else if (!string.IsNullOrEmpty(code))
                f = _flags.FirstOrDefault(x => string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase));

            if (f == null)
                return new FlagCaptureResult { Reason = "wrong_code" };

            if (f.OwnerTeam == player.Team)
                return new FlagCaptureResult { Reason = "own_flag" };

            if (FlagType == "statica")
            {
                if (f.Locked)
                    return new FlagCaptureResult { Reason = "locked" };
                f.OwnerTeam = player.Team;
                f.Locked = true;
            }
            else // dinamica
            {
                f.OwnerTeam = player.Team;
            }
        }

        player.Flags++;
        NotifyStateChanged();

        if (FlagType == "statica")
        {
            if (FlagEndOnCapture)
            {
                TrySetEndReason("first_capture");
                EndGame();
            }
            else if (TeamOwnsAllFlags(player.Team))
            {
                TrySetEndReason("all_flags");
                EndGame();
            }
        }
        else if (FlagType == "dinamica")
        {
            if (FlagEndOnAll && TeamOwnsAllFlags(player.Team))
            {
                TrySetEndReason("all_flags");
                EndGame();
            }
        }

        return new FlagCaptureResult { Ok = true };
    }

    private int TeamOwnedFlags(int team)
    {
        lock (_flagsLock)
        {
            return _flags.Count(f => f.OwnerTeam == team);
        }
    }

    private bool TeamOwnsAllFlags(int team)
    {
        lock (_flagsLock)
        {
            return _flags.Count > 0 && TeamOwnedFlags(team) >= _flags.Count;
        }
    }

    // ── Dominio / Bomba ──

    /// <summary>Phone claims the target for dominio: sets its team as dominating.</summary>
    public bool ClaimDominio(int playerId, int team)
    {
        if (Status != "in_game" || Mode != "dominio") return false;
        if (!_players.TryGetValue(playerId, out var p)) return false;

        int t = team >= 1 && team <= 4 ? team : p.Team;
        lock (_lock)
        {
            if (DominioTeam != t)
            {
                // Accrue held time for previous team
                if (DominioTeam >= 1 && DominioTeam <= 4)
                {
                    _teamHeldSeconds[DominioTeam] += (long)(DateTime.UtcNow - _dominioHeldSince).TotalSeconds;
                }
                DominioTeam = t;
                _dominioHeldSince = DateTime.UtcNow;
            }
        }
        NotifyStateChanged();
        return true;
    }

    public void SetDominioTeam(int team)
    {
        lock (_lock)
        {
            if (DominioTeam >= 1 && DominioTeam <= 4)
                _teamHeldSeconds[DominioTeam] += (long)(DateTime.UtcNow - _dominioHeldSince).TotalSeconds;
            DominioTeam = team >= 1 && team <= 4 ? team : 0;
            _dominioHeldSince = DateTime.UtcNow;
        }
        NotifyStateChanged();
    }

    public BombDefuseResult TryDefuse(int playerId, string code)
    {
        if (Status != "in_game" || Mode != "bomb" || _bombDefused)
            return new BombDefuseResult { Success = false, Reason = "not_active" };

        if (string.IsNullOrEmpty(BombDefuseCode))
            return new BombDefuseResult { Success = false, Reason = "not_active" };

        if (!_players.TryGetValue(playerId, out var p))
            return new BombDefuseResult { Success = false, Reason = "unknown_player" };

        if (string.Equals(code.Trim(), BombDefuseCode, StringComparison.OrdinalIgnoreCase))
        {
            _bombDefused = true;
            _defuserTeam = p.Team;
            _defuseTimeSec = Math.Max(0, TimeMinutes * 60 - TimeLeftSec);
            TrySetEndReason("defused");
            EndGame();
            return new BombDefuseResult { Success = true };
        }
        return new BombDefuseResult { Success = false, Reason = "wrong_code" };
    }

    // ── Operator (admin) game flow ──

    /// <summary>Operator presses Start: begins the waiting (stall) phase if at least 2 teams are present.</summary>
    public string StartWaiting()
    {
        string error = "";
        bool shouldNotify = false;

        lock (_lock)
        {
            if (Status != "lobby")
                return "Partita già in corso.";

            int teams = ActiveTeamCount(_players.Values.ToList());
            if (teams < 2)
                return "Servono almeno 2 squadre.";

            if (Mode == "catturabandiera" && FlagType != "sparsa")
            {
                Status = "assigning";
                Countdown = 0;
                lock (_flagsLock)
                {
                    _flags.Clear();
                }
                _assignedTeams.Clear();
                foreach (var p in _players.Values)
                {
                    p.Ready = false;
                    p.Connected = true;
                }
                // Statica senza NFC: i codici delle bandiere si generano subito (identità della bandiera),
                // poi si passa automaticamente alla fase "Preparati" (pronta).
                if (!FlagUseNfc && FlagType == "statica")
                {
                    foreach (var t in _players.Values.Select(p => p.Team).Where(t => t >= 1 && t <= 4).Distinct())
                    {
                        CreateTeamFlag(t, withCode: true);
                    }
                    lock (_flagsLock)
                    {
                        _assignedTeams.UnionWith(_flags.Select(f => f.Team));
                    }
                    Status = "preparing";
                }
                shouldNotify = true;
                return "";
            }

            foreach (var p in _players.Values)
            {
                p.Ready = false;
                p.Connected = true;
            }
            Status = "preparing";
            Countdown = 0;
            shouldNotify = true;
            return "";
        }

        if (shouldNotify) NotifyStateChanged();
    }

    /// <summary>Registers a team's base flag (NFC) during the assigning phase.</summary>
    public FlagAssignResult AssignFlag(int playerId, string uid)
    {
        bool shouldNotify = false;
        FlagAssignResult result;
        
        lock (_flagsLock)
        {
            if (Status != "assigning" || Mode != "catturabandiera" || FlagType == "sparsa" || !FlagUseNfc)
                return new FlagAssignResult { Success = false, Reason = "not_assigning" };
            if (string.IsNullOrWhiteSpace(uid) || !_players.TryGetValue(playerId, out var p))
                return new FlagAssignResult { Success = false, Reason = "unknown_player" };

            int team = p.Team;
            if (team < 1 || team > 4)
                return new FlagAssignResult { Success = false, Reason = "unknown_player" };

            var conflict = _flags.FirstOrDefault(f => f.Team != team &&
                string.Equals(f.Uid, uid.Trim(), StringComparison.OrdinalIgnoreCase));
            if (conflict != null)
                return new FlagAssignResult { Success = false, Reason = "already_used" };

            var existing = _flags.FirstOrDefault(f => f.Team == team);
            if (existing == null)
                CreateTeamFlag(team, withCode: false);

            _flags.First(f => f.Team == team).Uid = uid.Trim();
            _assignedTeams.Add(team);

            if (AllTeamsAssigned())
            {
                Status = "preparing";
                foreach (var ppl in _players.Values) ppl.Ready = false;
            }
            shouldNotify = true;
            result = new FlagAssignResult { Success = true, Done = _assignedTeams.Count, Total = _flags.Count > 0 ? _flags.Count : ActiveTeamCount(_players.Values.ToList()) };
        }
        
        if (shouldNotify) NotifyStateChanged();
        return result;
    }

    private Flag CreateTeamFlag(int team, bool withCode)
    {
        lock (_flagsLock)
        {
            var f = new Flag { Id = _nextFlagId++, Team = team, OwnerTeam = team };
            if (withCode)
            {
                var code = GenerateDefuseCode();
                while (_flags.Any(x => string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase)))
                    code = GenerateDefuseCode();
                f.Code = code;
            }
            _flags.Add(f);
            return f;
        }
    }

    private bool AllTeamsAssigned()
    {
        lock (_flagsLock)
        {
            var present = _players.Values.Select(p => p.Team).Where(t => t >= 1 && t <= 4).Distinct().ToList();
            return present.Count > 0 && present.All(_assignedTeams.Contains);
        }
    }

    /// <summary>Operator cancels the waiting phase and returns to lobby.</summary>
    public void CancelWaiting()
    {
        bool shouldNotify = false;
        if (Status == "preparing" || Status == "assigning")
        {
            lock (_lock)
            {
                if (Status == "preparing" || Status == "assigning")
                {
                    Status = "lobby";
                    Countdown = 0;
                    lock (_flagsLock)
                    {
                        _flags.Clear();
                    }
                    _assignedTeams.Clear();
                    foreach (var p in _players.Values) p.Ready = false;
                    shouldNotify = true;
                }
            }
        }
        if (shouldNotify) NotifyStateChanged();
    }

    /// <summary>Cancel countdown when all players unready during countdown.</summary>
    private void CancelCountdown()
    {
        lock (_lock)
        {
            if (Status != "countdown") return;
            Status = "preparing";
            Countdown = 0;
            foreach (var p in _players.Values) p.Ready = false;
            NotifyStateChanged();
        }
    }

    private const int CountdownSeconds = 10;

    private void StartCountdown()
    {
        bool shouldNotify = false;
        long gameStartMs = 0;
        lock (_lock)
        {
            if (Status != "preparing" && Status != "break") return;
            Status = "countdown";
            Countdown = CountdownSeconds;
            _countdownStartTime = DateTime.UtcNow;
            // Pre-calculate the EXACT moment game will start (server-authoritative)
            gameStartMs = new DateTimeOffset(_countdownStartTime.Value.AddSeconds(CountdownSeconds)).ToUnixTimeMilliseconds();
            shouldNotify = true;
        }
        if (shouldNotify) NotifyStateChanged();

        _ = Task.Run(async () =>
        {
            DateTime start = DateTime.UtcNow;
            for (int i = CountdownSeconds; i >= 1; i--)
            {
                // Recompute remaining to stay precise regardless of scheduling jitter
                double elapsed = (DateTime.UtcNow - _countdownStartTime!.Value).TotalSeconds;
                int remaining = Math.Max(1, CountdownSeconds - (int)elapsed);
                Countdown = remaining;
                NotifyStateChanged();
                await Task.Delay(200);
            }
            if (Status == "countdown")
            {
                // Ensure the full countdown seconds elapsed for precision
                var waited = (DateTime.UtcNow - _countdownStartTime.Value).TotalSeconds;
                if (waited < CountdownSeconds) await Task.Delay(TimeSpan.FromMilliseconds((CountdownSeconds - waited) * 1000));

                if (_countdownResume)
                {
                    _countdownResume = false;
                    ResumeFromFlagBreak();
                }
                else
                {
                    StartGame();
                }
            }
        });
    }

    public void StartGame()
    {
        lock (_timerLock)
        {
            Status = "in_game";
            Countdown = 0;
            _countdownResume = false;
            TimeLeftSec = TimeMinutes * 60;
            _gameStartTime = DateTime.UtcNow;
            Joinable = false;
            ResetEndReason();
            EndReason = "timer";
            _endReasonSet = true; // Timer is the default for new game
            _bombDefused = false;
            _defuseTimeSec = 0;
            DominioTeam = 0;
            _dominioHeldSince = DateTime.UtcNow;
            Array.Clear(_teamHeldSeconds, 0, _teamHeldSeconds.Length);
            _flagsCaptured = 0;
            _roundBoundaryBreak = false;

            // Statica/Dinamica: riporta ogni bandiera alla squadra a cui è stata assegnata.
            lock (_flagsLock)
            {
                foreach (var f in _flags)
                {
                    f.OwnerTeam = f.Team;
                    f.Locked = false;
                }
            }

            foreach (var p in _players.Values)
            {
                p.Connected = true;
                p.Deaths = 0;
                p.Flags = 0;
                p.UsedCards.Clear();
            }

            BombDefuseCode = Mode == "bomb" ? GenerateDefuseCode() : "";
            FlagCode = FlagType == "sparsa" && Mode == "catturabandiera" && !FlagUseNfc ? GenerateDefuseCode() : "";

            NotifyStateChanged();
            StartGameTimer();
        }
    }

    /// <summary>Restarts the countdown timer from the CURRENT TimeLeftSec (start or flag-break resume).</summary>
    private void StartGameTimer()
    {
        lock (_timerLock)
        {
            _gameTimer?.Dispose();
            var endTime = DateTime.UtcNow.AddSeconds(Math.Max(1, TimeLeftSec));
            _gameTimer = new Timer(_ =>
            {
                long remaining;
                lock (_timerLock)
                {
                    remaining = (long)(endTime - DateTime.UtcNow).TotalSeconds;
                }
                if (remaining > 0)
                {
                    lock (_timerLock)
                    {
                        if (TimeLeftSec != (int)remaining)
                        {
                            TimeLeftSec = (int)remaining;
                            NotifyStateChanged();
                        }
                    }
                }
                else
                {
                    lock (_timerLock)
                    {
                        TimeLeftSec = 0;
                    }
                    EndGame();
                }
            }, null, 250, 500);
        }
    }

    private static string GenerateDefuseCode()
    {
        return RandomNumberGenerator.GetInt32(1000, 10000).ToString();
    }

    /// <summary>Regenerates the non-NFC flag code at each round restart (nuova bandiera).</summary>
    private void RegenerateFlagCode()
    {
        if (Mode != "catturabandiera" || FlagUseNfc) return;
        var newCode = GenerateDefuseCode();
        while (newCode == FlagCode) newCode = GenerateDefuseCode();
        FlagCode = newCode;
    }

    public void PauseGame()
    {
        bool shouldNotify = false;
        lock (_timerLock)
        {
            if (Status == "in_game")
            {
                Status = "paused";
                _gameTimer?.Change(Timeout.Infinite, Timeout.Infinite);
                shouldNotify = true;
            }
        }
        if (shouldNotify) NotifyStateChanged();
    }

    public void ResumeGame()
    {
        bool shouldNotify = false;
        lock (_timerLock)
        {
            if (Status == "paused")
            {
                Status = "in_game";
                _gameTimer?.Change(1000, 1000);
                shouldNotify = true;
            }
        }
        if (shouldNotify) NotifyStateChanged();
    }

    /// <summary>Emergency stop: results are NULL, all devices stop immediately.</summary>
    public void EmergencyStop()
    {
        lock (_timerLock)
        {
            _gameTimer?.Change(Timeout.Infinite, Timeout.Infinite);
            Status = "results";
            TrySetEndReason("emergency_stop");
            TimeLeftSec = 0;
            Countdown = 0;
            NotifyStateChanged();
        }
    }

    /// <summary>After phones confirm the results, return everything to the lobby.</summary>
    public void ReturnToLobby()
    {
        lock (_timerLock)
        {
            _gameTimer?.Change(Timeout.Infinite, Timeout.Infinite);
            Status = "lobby";
            Countdown = 0;
            TimeLeftSec = 0;
            Joinable = true;
            BombDefuseCode = "";
            FlagCode = "";
            _flagsCaptured = 0;
            _roundBoundaryBreak = false;
            lock (_flagsLock)
            {
                _flags.Clear();
            }
            _assignedTeams.Clear();
            ResetEndReason();
            foreach (var p in _players.Values)
            {
                p.Ready = false;
                p.Connected = true;
            }
            NotifyStateChanged();
        }
    }

    public void EndGame()
    {
        lock (_timerLock)
        {
            _gameTimer?.Change(Timeout.Infinite, Timeout.Infinite);

            if (Status != "results")
            {
                if (Mode == "dominio" && DominioTeam >= 1 && DominioTeam <= 4)
                {
                    _teamHeldSeconds[DominioTeam] += (long)(DateTime.UtcNow - _dominioHeldSince).TotalSeconds;
                }
                Status = "results";
                Countdown = 0;
                TimeLeftSec = 0;

                SaveGameResults();
            }
            NotifyStateChanged();
        }
    }

    public GameResultsResponse GetResults()
    {
        var response = new GameResultsResponse
        {
            Valid = Status == "results",
            Mode = Mode,
            EndReason = EndReason,
            DefuseTimeSec = _defuseTimeSec
        };

        if (!response.Valid) return response;
        if (EndReason == "emergency_stop")
        {
            response.WinnerTeam = 0;
            return response; // teams list left empty -> NULL results
        }

        var teams = _players.Values.Select(p => p.Team).Where(t => t >= 1 && t <= 4).Distinct().OrderBy(t => t).ToList();

        if (Mode == "deathmatch")
        {
            // Fewest deaths wins
            var best = teams.Count > 0 ? teams.Min(t => TeamDeaths(t)) : 0;
            var winners = teams.Where(t => TeamDeaths(t) == best).ToList();
            foreach (var t in teams)
            {
                bool win = winners.Contains(t);
                response.Teams.Add(new TeamResult
                {
                    Team = t,
                    TeamName = TeamNames[t],
                    Deaths = TeamDeaths(t),
                    Result = win ? (winners.Count > 1 ? "pareggio" : "vittoria") : "sconfitta",
                    Winner = win
                });
            }
            var winnerTeams = winners;
            response.WinnerTeam = winnerTeams.Count == 1 ? winnerTeams[0] : 0;
        }
        else if (Mode == "catturabandiera")
        {
            // Most flags wins. Sparsa: somma delle catture. Statica/Dinamica: bandiere possedute.
            bool owned = FlagType != "sparsa";
            var best = teams.Count > 0 ? teams.Max(t => owned ? TeamOwnedFlags(t) : TeamFlags(t)) : 0;
            var winners = teams.Where(t => (owned ? TeamOwnedFlags(t) : TeamFlags(t)) == best).ToList();
            foreach (var t in teams)
            {
                bool win = winners.Contains(t);
                response.Teams.Add(new TeamResult
                {
                    Team = t,
                    TeamName = TeamNames[t],
                    Flags = owned ? TeamOwnedFlags(t) : TeamFlags(t),
                    Result = win ? (winners.Count > 1 ? "pareggio" : "vittoria") : "sconfitta",
                    Winner = win
                });
            }
            response.WinnerTeam = winners.Count == 1 ? winners[0] : 0;
        }
        else if (Mode == "dominio")
        {
            long best = teams.Count > 0 ? teams.Max(t => _teamHeldSeconds[t]) : 0;
            var winners = teams.Where(t => _teamHeldSeconds[t] == best).ToList();
            foreach (var t in teams)
            {
                bool win = winners.Contains(t);
                response.Teams.Add(new TeamResult
                {
                    Team = t,
                    TeamName = TeamNames[t],
                    HeldSeconds = _teamHeldSeconds[t],
                    Result = win ? (winners.Count > 1 ? "pareggio" : "vittoria") : "sconfitta",
                    Winner = win
                });
            }
            response.WinnerTeam = winners.Count == 1 ? winners[0] : 0;
        }
        else if (Mode == "bomb")
        {
            // Bomba: server = bomba (difensore). Se disinnestata -> squadra disinnestante vince.
            // Se non disinnestata (esplosa / tempo scaduto) -> vince il difensore (server), esito "out of time".
            bool defused = EndReason == "defused";
            foreach (var t in teams)
            {
                bool win = defused && t == _defuserTeam;
                response.Teams.Add(new TeamResult
                {
                    Team = t,
                    TeamName = TeamNames[t],
                    Result = win ? "vittoria" : "sconfitta",
                    Winner = win
                });
            }
            response.WinnerTeam = defused ? _defuserTeam : 0;
        }

        return response;
    }

    private int TeamDeaths(int team) => _players.Values.Where(p => p.Team == team).Sum(p => p.Deaths);
    private int TeamFlags(int team) => _players.Values.Where(p => p.Team == team).Sum(p => p.Flags);

    // ── Heartbeat Check ──

    private void CheckHeartbeats(object? state)
    {
        bool changed = false;
        bool inActive = (Status == "in_game" || Status == "break" || Status == "paused"
                         || Status == "countdown" || Status == "preparing" || Status == "assigning"
                         || Status == "results");
        
        // Snapshot to avoid modifying collection during iteration
        var playersSnapshot = _players.Values.ToList();
        
        foreach (var player in playersSnapshot)
        {
            bool stale = DateTime.UtcNow - player.LastHeartbeat > HeartbeatTimeout;
            if (!stale) continue;

            if (inActive)
            {
                // In partita: non si rimuove, si segnala e si azzera la connessione.
                if (player.Connected)
                {
                    player.Connected = false;
                    changed = true;
                }
            }
            else if (_players.TryRemove(player.Id, out _))
            {
                // In lobby: timeout = il giocatore viene buttato fuori
                changed = true;
            }
        }
        if (changed) NotifyStateChanged();
    }

    // ── Query Methods ──

    public GameStatusResponse GetStatus(int playerId = 0)
    {
        Dictionary<int, int> teamFlags;
        Dictionary<int, string> flagCodes;
        
        lock (_flagsLock)
        {
            teamFlags = Mode == "catturabandiera" && FlagType != "sparsa"
                ? _flags.GroupBy(f => f.OwnerTeam).ToDictionary(g => g.Key, g => g.Count())
                : new Dictionary<int, int>();
            flagCodes = FlagType == "statica" && !FlagUseNfc
                ? _flags.Where(f => !string.IsNullOrEmpty(f.Code)).ToDictionary(f => f.Team, f => f.Code)
                : new Dictionary<int, string>();
        }

        var resp = new GameStatusResponse
        {
            Status = Status,
            Mode = Mode,
            PlayerCount = _players.Count,
            MaxPlayers = MaxPlayers,
            TimeLeftSec = TimeLeftSec,
            TimeMinutes = TimeMinutes,
            Teams = Teams,
            Joinable = Joinable,
            RequireReady = RequireReady,
            RemotePause = RemotePause,
            Countdown = Countdown,
            CountdownStartMs = _countdownStartTime is DateTime cds1 ? new DateTimeOffset(cds1).ToUnixTimeMilliseconds() : 0,
            CountdownResume = _countdownResume,
            // During countdown: pre-calculated target timestamp based on CURRENT countdown remaining.
            // After game start: actual game start time.
            GameStartMs = (Status == "countdown" && _countdownStartTime is DateTime cds2)
                ? new DateTimeOffset(cds2.AddSeconds(CountdownSeconds)).ToUnixTimeMilliseconds()
                : (_gameStartTime is DateTime gst ? new DateTimeOffset(gst).ToUnixTimeMilliseconds() : 0),
            DominioTeam = DominioTeam,
            BombDefuseCode = BombDefuseCode,
            NfcFlags = FlagUseNfc,
            FlagTarget = FlagTarget,
            FlagsCaptured = FlagsCaptured,
            FlagStopOnCapture = FlagStopOnCapture,
            FlagEndOnAll = FlagEndOnAll,
            FlagType = FlagType,
            FlagEndOnCapture = FlagEndOnCapture,
            AssignTotal = Status == "assigning" ? ActiveTeamCount(_players.Values.ToList()) : 0,
            AssignDone = _assignedTeams.Count,
            TeamFlags = teamFlags,
            FlagCodes = flagCodes,
            CardsVersion = _cardsVersion,
            EndReason = EndReason,
            OpenPagesFromLobby = OpenPagesFromLobby,
            OpenPagesFromDashboard = OpenPagesFromDashboard
        };

        if (playerId > 0)
        {
            var (push, pushVersion, fetch) = GetPhoneSyncData(playerId);
            if (push != null)
            {
                resp.PushCards = push;
                resp.PushVersion = pushVersion;
            }
            resp.FetchCards = fetch;
        }

        return resp;
    }

    /// <summary>Code della bandiera non-NFC: lo vede SOLO l'operatore (pagina admin).</summary>
    public string GetAdminFlagCode() => FlagCode;

    public List<PlayerResponse> GetPlayers()
    {
        return _players.Values.Select(p => new PlayerResponse
        {
            Id = p.Id,
            Name = p.Name,
            Team = p.Team,
            Connected = p.Connected,
            Ready = p.Ready,
            Score = Mode == "deathmatch" ? p.Deaths : p.Flags
        }).ToList();
    }

    public Dictionary<int, int> GetScores()
    {
        var dict = new Dictionary<int, int>();
        foreach (var p in _players.Values)
            dict[p.Id] = Mode == "deathmatch" ? p.Deaths : p.Flags;
        return dict;
    }

    public void UpdateSettings(AdminSettingsRequest req)
    {
        if (req.Mode != null) Mode = req.Mode;
        if (req.MaxPlayers.HasValue) MaxPlayers = req.MaxPlayers.Value;
        if (req.TimeMinutes.HasValue) TimeMinutes = req.TimeMinutes.Value;
        if (req.Teams.HasValue) Teams = req.Teams.Value;
        if (req.Joinable.HasValue) Joinable = req.Joinable.Value;
        if (req.RequireReady.HasValue) RequireReady = req.RequireReady.Value;
        if (req.RemotePause.HasValue) RemotePause = req.RemotePause.Value;
        if (req.FlagUseNfc.HasValue) FlagUseNfc = req.FlagUseNfc.Value;
        if (req.FlagTarget.HasValue) FlagTarget = Math.Max(1, req.FlagTarget.Value);
        if (req.FlagStopOnCapture.HasValue) FlagStopOnCapture = req.FlagStopOnCapture.Value;
        if (req.FlagEndOnAll.HasValue) FlagEndOnAll = req.FlagEndOnAll.Value;
        if (req.FlagType != null) FlagType = req.FlagType;
        if (req.FlagEndOnCapture.HasValue) FlagEndOnCapture = req.FlagEndOnCapture.Value;
        if (req.OpenPagesFromLobby.HasValue) OpenPagesFromLobby = req.OpenPagesFromLobby.Value;
        if (req.OpenPagesFromDashboard.HasValue) OpenPagesFromDashboard = req.OpenPagesFromDashboard.Value;
        if (!FlagUseNfc)
        {
            FlagTarget = 1;
            if (FlagType == "dinamica") FlagType = "sparsa"; // dinamica solo NFC
        }
        NotifyStateChanged();
    }

    private void SaveGameResults()
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            // Default EndReason to "timer" if not set (safety net)
            var endReason = string.IsNullOrEmpty(EndReason) ? "timer" : EndReason;

            var result = new GameResult
            {
                StartedAt = _gameStartTime ?? DateTime.UtcNow.AddMinutes(-TimeMinutes),
                EndedAt = DateTime.UtcNow,
                Mode = Mode,
                DurationMinutes = TimeMinutes,
                PlayerCount = _players.Count,
                Valid = endReason != "emergency_stop",
                EndReason = endReason,
                PlayerData = endReason == "emergency_stop"
                    ? "[]"
                    : JsonSerializer.Serialize(_players.Values.Select(p => new
                    {
                        p.Id,
                        p.Name,
                        p.Team,
                        p.Deaths,
                        p.Flags,
                        HeldSeconds = Mode == "dominio" ? _teamHeldSeconds[p.Team] : 0
                    }))
            };

            db.GameResults.Add(result);
            db.SaveChanges();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[SaveGameResults] Error saving game results: {ex.Message}");
        }
    }

    // ── Carte NFC autorizzate ──

    /// <summary>Riceve dal telefono la lista di carte da cui può leggere (sparsa NFC "qualsiasi carta autorizzata").</summary>
    public void SyncPlayerCards(int playerId, List<NfcCardDto> cards)
    {
        lock (_playerCardsLock)
        {
            _playerCards[playerId] = cards.Select(c => new NfcCardDto { Name = c.Name, Id = c.Id.Trim(), Team = c.Team }).ToList();
        }
    }

    /// <summary>Usa le carte di un telefono come baseline autorizzata per tutti i giocatori.</summary>
    public void SetAuthorizedCards(IEnumerable<NfcCardDto> cards)
    {
        bool shouldNotify = false;
        lock (_cardsLock)
        {
            _authorizedCards.Clear();
            foreach (var c in cards)
            {
                if (!string.IsNullOrWhiteSpace(c.Id)
                    && !_authorizedCards.Any(x => string.Equals(x.Id, c.Id.Trim(), StringComparison.OrdinalIgnoreCase)))
                    _authorizedCards.Add(new NfcCardDto { Name = c.Name, Id = c.Id.Trim(), Team = c.Team });
            }
            _cardsVersion++;
            SaveCards();
            shouldNotify = true;
        }
        if (shouldNotify) NotifyStateChanged();
    }

    /// <summary>Carte autorizzate + eventuale merge con le carte di un singolo giocatore non ancora condivise.</summary>
    public CardsResponse GetCardsForPlayer(int playerId)
    {
        var cards = _authorizedCards.ToList();
        lock (_playerCardsLock)
        {
            if (_playerCards.TryGetValue(playerId, out var mine))
            {
                foreach (var c in mine)
                {
                    if (!cards.Any(x => string.Equals(x.Id, c.Id, StringComparison.OrdinalIgnoreCase)))
                        cards.Add(new NfcCardDto { Name = c.Name, Id = c.Id, Team = c.Team });
                }
            }
        }
        return new CardsResponse { Version = _cardsVersion, Cards = cards };
    }

    private void LoadCards()
    {
        try
        {
            if (File.Exists(_cardsFilePath))
            {
                var stored = JsonSerializer.Deserialize<List<NfcCardDto>>(File.ReadAllText(_cardsFilePath));
                if (stored != null) _authorizedCards.AddRange(stored);
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[LoadCards] Error loading cards: {ex.Message}");
        }
    }

    private void SaveCards()
    {
        try
        {
            File.WriteAllText(_cardsFilePath, JsonSerializer.Serialize(_authorizedCards));
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[SaveCards] Error saving cards: {ex.Message}");
        }
    }

    // ── Password Management ──

    private const int Pbkdf2Iterations = 100000;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    private void LoadPassword()
    {
        try
        {
            if (File.Exists(_passwordFilePath))
            {
                var parts = File.ReadAllText(_passwordFilePath).Trim().Split(':');
                if (parts.Length == 2) { _passwordSalt = parts[0]; _passwordHash = parts[1]; }
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[LoadPassword] Error loading password: {ex.Message}");
        }
    }

    private void SavePassword(string salt, string hash)
    {
        _passwordSalt = salt;
        _passwordHash = hash;
        File.WriteAllText(_passwordFilePath, $"{salt}:{hash}");
    }

    private static string GenerateSalt()
    {
        var bytes = new byte[SaltSize];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static string HashPassword(string password, string salt)
    {
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            Convert.FromHexString(salt),
            Pbkdf2Iterations,
            HashAlgorithmName.SHA256,
            HashSize);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public bool IsPasswordSet() => _passwordHash != null;

    public bool VerifyPassword(string password)
    {
        if (_passwordHash == null || _passwordSalt == null) return false;
        return HashPassword(password, _passwordSalt) == _passwordHash;
    }

    public bool SetPassword(string currentPassword, string newPassword)
    {
        if (_passwordHash != null && !VerifyPassword(currentPassword)) return false;
        if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 4) return false;
        var salt = GenerateSalt();
        var hash = HashPassword(newPassword, salt);
        SavePassword(salt, hash);
        InvalidateAdminToken();
        return true;
    }

    public bool SetPasswordFirst(string newPassword)
    {
        if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 4) return false;
        var salt = GenerateSalt();
        var hash = HashPassword(newPassword, salt);
        SavePassword(salt, hash);
        InvalidateAdminToken();
        return true;
    }

    public string? CreateAdminToken()
    {
        lock (_tokenLock)
        {
            if (!IsPasswordSet()) return null;
            _adminToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
            return _adminToken;
        }
    }

    public bool ValidateAdminToken(string? token)
    {
        if (string.IsNullOrEmpty(token)) return false;
        lock (_tokenLock)
        {
            return _adminToken != null && _adminToken.Equals(token, StringComparison.Ordinal);
        }
    }

    public void InvalidateAdminToken()
    {
        lock (_tokenLock)
        {
            _adminToken = null;
        }
    }

    // ── Card Management ──

    public bool AddCard(string name, string id, int team)
    {
        lock (_lock)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            if (_authorizedCards.Any(c => c.Id.Equals(id, StringComparison.OrdinalIgnoreCase))) return false;
            _authorizedCards.Add(new NfcCardDto { Name = name.Trim(), Id = id.Trim(), Team = team });
            _cardsVersion++;
            SaveCards();
            return true;
        }
    }

    public bool RemoveCard(string id)
    {
        lock (_lock)
        {
            var removed = _authorizedCards.RemoveAll(c => c.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
            if (removed > 0) { _cardsVersion++; SaveCards(); }
            return removed > 0;
        }
    }

    public bool UpdateCardTeam(string id, int team)
    {
        lock (_lock)
        {
            var card = _authorizedCards.FirstOrDefault(c => c.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
            if (card == null) return false;
            card.Team = team;
            _cardsVersion++;
            SaveCards();
            return true;
        }
    }

    public List<NfcCardDto> GetAllCardsForAdmin()
    {
        lock (_lock)
        {
            return _authorizedCards.Select(c => new NfcCardDto { Name = c.Name, Id = c.Id, Team = c.Team }).ToList();
        }
    }

    // ── Clear DB ──

    public void ClearGames()
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Data.AppDbContext>();
        db.GameResults.RemoveRange(db.GameResults);
        db.SaveChanges();
    }

    public void ClearCards()
    {
        lock (_cardsLock)
        {
            _authorizedCards.Clear();
            _cardsVersion++;
            SaveCards();
        }
    }

    public void ClearPlayers()
    {
        _players.Clear();
        _nextPlayerId = 1;
        NotifyStateChanged();
    }

    public void ClearAll()
    {
        ClearGames();
        ClearCards();
        ClearPlayers();
        ReturnToLobby();
    }

    // ── Push/Fetch Cards ──

    public void PushCardsToAllPhones()
    {
        lock (_cardsLock)
        {
            var cards = _authorizedCards.Select(c => new NfcCardDto { Name = c.Name, Id = c.Id, Team = c.Team }).ToList();
            foreach (var p in _players.Keys)
            {
                _pendingCardPush[p] = new PendingCardPush
                {
                    Cards = cards,
                    Version = _cardsVersion,
                    RetryCount = 0,
                    CreatedAt = DateTime.UtcNow
                };
            }
        }
        NotifyStateChanged();
    }

    public void PushCardsToPhone(int playerId)
    {
        lock (_cardsLock)
        {
            var cards = _authorizedCards.Select(c => new NfcCardDto { Name = c.Name, Id = c.Id, Team = c.Team }).ToList();
            _pendingCardPush[playerId] = new PendingCardPush
            {
                Cards = cards,
                Version = _cardsVersion,
                RetryCount = 0,
                CreatedAt = DateTime.UtcNow
            };
        }
        NotifyStateChanged();
    }

    public void RequestCardsFromPhone(int playerId)
    {
        _pendingCardFetch[playerId] = true;
        NotifyStateChanged();
    }

    public void RequestCardsFromAllPhones()
    {
        lock (_lock)
        {
            foreach (var p in _players.Keys)
            {
                _pendingCardFetch[p] = true;
            }
        }
        NotifyStateChanged();
    }

    /// <summary>Client acknowledges receipt of pushed cards.</summary>
    public void AcknowledgeCardPush(int playerId, int version)
    {
        if (_pendingCardPush.TryGetValue(playerId, out var pending))
        {
            // Only remove if versions match (prevents stale acks)
            if (pending.Version == version)
            {
                _pendingCardPush.TryRemove(playerId, out _);
            }
        }
    }

    public (List<NfcCardDto>? pushCards, int pushVersion, bool fetchCards) GetPhoneSyncData(int playerId)
    {
        List<NfcCardDto>? push = null;
        int pushVersion = 0;
        
        if (_pendingCardPush.TryGetValue(playerId, out var pending))
        {
            // Only send if not too many retries (max 3)
            if (pending.RetryCount < 3)
            {
                push = pending.Cards;
                pushVersion = pending.Version;
                pending.RetryCount++;
            }
            // If max retries reached, don't send again - will be cleaned up on ack or next push
        }

        bool fetch = _pendingCardFetch.TryRemove(playerId, out _);
        return (push, pushVersion, fetch);
    }

    private bool _disposed;

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_disposed) return;
        _disposed = true;

        if (disposing)
        {
            lock (_timerLock)
            {
                _gameTimer?.Dispose();
                _gameTimer = null;
            }
            _heartbeatCheckTimer?.Dispose();
            _heartbeatCheckTimer = null;
        }
    }

    ~GameStateManager()
    {
        Dispose(false);
    }
}

public class BombDefuseResult
{
    public bool Success { get; set; }
    public string Reason { get; set; } = "";
}
