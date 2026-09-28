using System.Collections.Concurrent;
using System.Text.Json;
using System.Diagnostics;
using CalvarinaServer.Data;
using CalvarinaServer.Models;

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
}

public class NfcCardEntry
{
    public string Name { get; set; } = "";
    public string Id { get; set; } = "";
    public int Team { get; set; }
    public int ScannedByPlayerId { get; set; } = 0; // 0 = admin added, >0 = scanned by player
}

public class GameStateManager
{
    private readonly ConcurrentDictionary<int, Player> _players = new();
    private int _nextPlayerId = 1;
    private readonly object _lock = new();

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
    public string FlagType { get; set; } = "statica"; // sparsa | statica | dinamica
    public int FlagTarget { get; set; } = 5; // bandiere da catturare per vincere (sparsa only)
    public bool FlagStopOnCapture { get; set; } = true;
    public bool FlagEndOnAll { get; set; } = false; // finisce quando tutte le bandiere vergini sono prese
    public bool FlagResetOnCapture { get; set; } = false; // resetta bandiere catturate (sparsa)

    // Page access settings
    public bool OpenPagesFromLobby { get; set; } = true;
    public bool OpenPagesFromDashboard { get; set; } = true;

    // Admin password (null = no password required)
    private string? _adminPassword;

    // NFC card storage (server-side)
    private readonly List<NfcCardEntry> _cards = new();
    private int _cardVersion = 0;
    private int _fetchCardsVersion = 0;

    // Flag ownership tracking (catturabandiera)
    // card_id → team that currently owns the flag
    private readonly Dictionary<string, int> _flagOwnership = new(StringComparer.OrdinalIgnoreCase);
    // card_ids that have never been stolen (for statica virginity check)
    private readonly HashSet<string> _virginFlags = new(StringComparer.OrdinalIgnoreCase);
    private int _flagVersion = 0;

    // Game runtime
    public int TimeLeftSec { get; private set; }
    public int Countdown { get; private set; }
    private DateTime? _gameStartTime;
    private DateTime? _countdownStartTime;
    private Timer? _gameTimer;
    private Timer? _heartbeatCheckTimer;
    private readonly IServiceProvider _serviceProvider;

    // Dominio / Bomba (server-as-device) state
    public int DominioTeam { get; private set; }
    private DateTime _dominioHeldSince;
    private readonly long[] _teamHeldSeconds = new long[5];

    public string BombDefuseCode { get; private set; } = "";
    public string EndReason { get; private set; } = "";
    private bool _bombDefused;
    private int _defuseTimeSec;
    private int _defuserTeam;

    public event Action? OnStateChanged;

    private static readonly TimeSpan HeartbeatTimeout = TimeSpan.FromSeconds(30);

    public static readonly string[] TeamNames = { "", "Rossa", "Blu", "Gialla", "Viola" };
    public static readonly string[] TeamColors = { "", "#ef4444", "#3b82f6", "#eab308", "#a855f7" };

    public GameStateManager(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
        _heartbeatCheckTimer = new Timer(CheckHeartbeats, null, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(5));
#if DEBUG
        DebugLog.Info(nameof(GameStateManager), "Initialized");
#endif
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
#if DEBUG
        using var _ = DebugLog.Scope(nameof(AddPlayer), $"name={name}, team={team}");
        DebugLog.Data(nameof(AddPlayer), "Status", Status);
        DebugLog.Data(nameof(AddPlayer), "Joinable", Joinable);
        DebugLog.Data(nameof(AddPlayer), "PlayersCount", _players.Count);
        DebugLog.Data(nameof(AddPlayer), "MaxPlayers", MaxPlayers);
#endif

        lock (_lock)
        {
            if (Status != "lobby" || !Joinable || _players.Count >= MaxPlayers)
            {
#if DEBUG
                DebugLog.Warn(nameof(AddPlayer), "Rejected: lobby closed or full");
#endif
                return -1;
            }

            var norm = Normalize(name);
            if (norm.Length == 0)
            {
#if DEBUG
                DebugLog.Warn(nameof(AddPlayer), "Rejected: empty name");
#endif
                return -1;
            }

            bool duplicate = _players.Values.Any(p =>
                p.Team == team && Normalize(p.Name) == norm);
            if (duplicate)
            {
#if DEBUG
                DebugLog.Warn(nameof(AddPlayer), $"Rejected: duplicate name '{name}' in team {team}");
#endif
                return -2;
            }

            int id = Interlocked.Increment(ref _nextPlayerId);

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
            OnStateChanged?.Invoke();

#if DEBUG
            DebugLog.Info(nameof(AddPlayer), $"Created playerId={id}, team={team}");
#endif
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
        if (_players.TryGetValue(playerId, out var player) && Status == "preparing")
        {
            player.Ready = !player.Ready;
            OnStateChanged?.Invoke();

            // Only when ALL squads/players are ready -> start countdown
            if (RequireReady && AllReady())
            {
                StartCountdown();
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
            OnStateChanged?.Invoke();
            return true;
        }
        return false;
    }

    /// <summary>Registers a scoring event (death or flag) attributed to a player.</summary>
    public bool AddScore(int playerId, int amount)
    {
        if (_players.TryGetValue(playerId, out var player))
        {
            if (Mode == "deathmatch")
            {
                if (amount >= 0) player.Deaths += amount;
            }
            else if (Mode == "catturabandiera")
            {
                if (amount >= 0) player.Flags += amount;
            }
            else
            {
                player.Flags += amount;
            }
            OnStateChanged?.Invoke();
            return true;
        }
        return false;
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
        OnStateChanged?.Invoke();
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
        OnStateChanged?.Invoke();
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
            EndReason = "defused";
            EndGame();
            return new BombDefuseResult { Success = true };
        }
        return new BombDefuseResult { Success = false, Reason = "wrong_code" };
    }

    // ── Operator (admin) game flow ──

    /// <summary>Operator presses Start: begins the waiting (stall) phase if at least 2 teams are present.</summary>
    public string StartWaiting()
    {
        lock (_lock)
        {
            if (Status != "lobby")
                return "Partita già in corso.";

            int teams = ActiveTeamCount(_players.Values.ToList());
            if (teams < 2)
                return "Servono almeno 2 squadre.";

            foreach (var p in _players.Values)
            {
                p.Ready = false;
                p.Connected = true;
            }
            Status = "preparing";
            Countdown = 0;
            OnStateChanged?.Invoke();
            return "";
        }
    }

    /// <summary>Operator cancels the waiting phase and returns to lobby.</summary>
    public void CancelWaiting()
    {
        if (Status == "preparing")
        {
            Status = "lobby";
            Countdown = 0;
            foreach (var p in _players.Values) p.Ready = false;
            OnStateChanged?.Invoke();
        }
    }

    private void StartCountdown()
    {
        lock (_lock)
        {
            if (Status != "preparing") return;
            Status = "countdown";
            Countdown = 5;
            _countdownStartTime = DateTime.UtcNow;
            OnStateChanged?.Invoke();
        }

        _ = Task.Run(async () =>
        {
            DateTime start = DateTime.UtcNow;
            for (int i = 5; i >= 1; i--)
            {
                // Recompute remaining to stay precise regardless of scheduling jitter
                double elapsed = (DateTime.UtcNow - _countdownStartTime!.Value).TotalSeconds;
                int remaining = Math.Max(1, 5 - (int)elapsed);
                Countdown = remaining;
                OnStateChanged?.Invoke();
                await Task.Delay(200);
            }
            if (Status == "countdown")
            {
                // Ensure the full 5 seconds elapsed for precision (max 0.5s error guarantee)
                var waited = (DateTime.UtcNow - _countdownStartTime.Value).TotalSeconds;
                if (waited < 5.0) await Task.Delay(TimeSpan.FromMilliseconds((5.0 - waited) * 1000));
                StartGame();
            }
        });
    }

    public void StartGame()
    {
#if DEBUG
        using var _ = DebugLog.Scope(nameof(StartGame));
        DebugLog.Data(nameof(StartGame), "Mode", Mode);
        DebugLog.Data(nameof(StartGame), "TimeMinutes", TimeMinutes);
        DebugLog.Data(nameof(StartGame), "PlayersCount", _players.Count);
#endif

        Status = "in_game";
        Countdown = 0;
        TimeLeftSec = TimeMinutes * 60;
        _gameStartTime = DateTime.UtcNow;
        Joinable = false;
        EndReason = "timer";
        _bombDefused = false;
        _defuseTimeSec = 0;
        DominioTeam = 0;
        _dominioHeldSince = DateTime.UtcNow;
        Array.Clear(_teamHeldSeconds, 0, _teamHeldSeconds.Length);

        foreach (var p in _players.Values)
        {
            p.Connected = true;
            p.Deaths = 0;
            p.Flags = 0;
        }

        if (Mode == "bomb")
            BombDefuseCode = GenerateDefuseCode();

        // Initialize flag ownership for catturabandiera
        if (Mode == "catturabandiera")
            InitializeFlagOwnership();

        OnStateChanged?.Invoke();

#if DEBUG
        DebugLog.Info(nameof(StartGame), "Game started");
        if (Mode == "bomb")
            DebugLog.Data(nameof(StartGame), "BombDefuseCode", BombDefuseCode);
#endif

        var endTime = DateTime.UtcNow.AddSeconds(TimeMinutes * 60);
        _gameTimer = new Timer(_ =>
        {
            long remaining = (long)(endTime - DateTime.UtcNow).TotalSeconds;
            if (remaining > 0)
            {
                if (TimeLeftSec != (int)remaining)
                {
                    TimeLeftSec = (int)remaining;
                    OnStateChanged?.Invoke();
                }
            }
            else
            {
                TimeLeftSec = 0;
                EndGame();
            }
        }, null, 250, 500);
    }

    private static string GenerateDefuseCode()
    {
        var rnd = new Random();
        return rnd.Next(1000, 10000).ToString();
    }

    public void PauseGame()
    {
        if (Status == "in_game")
        {
            Status = "paused";
            _gameTimer?.Change(Timeout.Infinite, Timeout.Infinite);
            OnStateChanged?.Invoke();
        }
    }

    public void ResumeGame()
    {
        if (Status == "paused")
        {
            Status = "in_game";
            _gameTimer?.Change(1000, 1000);
            OnStateChanged?.Invoke();
        }
    }

    /// <summary>Emergency stop: results are NULL, all devices stop immediately.</summary>
    public void EmergencyStop()
    {
        _gameTimer?.Change(Timeout.Infinite, Timeout.Infinite);
        Status = "results";
        EndReason = "emergency_stop";
        TimeLeftSec = 0;
        Countdown = 0;
        OnStateChanged?.Invoke();
    }

    /// <summary>After phones confirm the results, return everything to the lobby.</summary>
    public void ReturnToLobby()
    {
        _gameTimer?.Change(Timeout.Infinite, Timeout.Infinite);
        Status = "lobby";
        Countdown = 0;
        TimeLeftSec = 0;
        Joinable = true;
        BombDefuseCode = "";
        EndReason = "";
        foreach (var p in _players.Values)
        {
            p.Ready = false;
            p.Connected = true;
        }
        OnStateChanged?.Invoke();
    }

    public void EndGame()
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
        OnStateChanged?.Invoke();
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
            // Most flags wins
            var best = teams.Count > 0 ? teams.Max(t => TeamFlags(t)) : 0;
            var winners = teams.Where(t => TeamFlags(t) == best).ToList();
            foreach (var t in teams)
            {
                bool win = winners.Contains(t);
                response.Teams.Add(new TeamResult
                {
                    Team = t,
                    TeamName = TeamNames[t],
                    Flags = TeamFlags(t),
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
        foreach (var player in _players.Values)
        {
            if (DateTime.UtcNow - player.LastHeartbeat > HeartbeatTimeout)
            {
                // App chiusa o connessione persa: il giocatore viene buttato fuori
                if (_players.TryRemove(player.Id, out _))
                    changed = true;
            }
        }
        if (changed) OnStateChanged?.Invoke();
    }

    // ── Query Methods ──

    public GameStatusResponse GetStatus()
    {
        var (ownership, flagVersion) = GetFlagOwnership();
        var status = new GameStatusResponse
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
            CountdownStartMs = _countdownStartTime is DateTime cds ? new DateTimeOffset(cds).ToUnixTimeMilliseconds() : 0,
            GameStartMs = _gameStartTime is DateTime gst ? new DateTimeOffset(gst).ToUnixTimeMilliseconds() : 0,
            DominioTeam = DominioTeam,
            BombDefuseCode = BombDefuseCode,
            EndReason = EndReason,
            FlagUseNfc = FlagUseNfc,
            FlagType = FlagType,
            FlagTarget = FlagTarget,
            FlagStopOnCapture = FlagStopOnCapture,
            FlagEndOnAll = FlagEndOnAll,
            FlagResetOnCapture = FlagResetOnCapture,
            FlagVersion = flagVersion,
            FlagOwnership = ownership,
            CardVersion = GetCardVersion(),
            FetchCardsVersion = GetFetchCardsVersion(),
            OpenPagesFromLobby = OpenPagesFromLobby,
            OpenPagesFromDashboard = OpenPagesFromDashboard
        };
        return status;
    }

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
        if (req.FlagType != null) FlagType = req.FlagType;
        if (req.FlagTarget.HasValue) FlagTarget = req.FlagTarget.Value;
        if (req.FlagStopOnCapture.HasValue) FlagStopOnCapture = req.FlagStopOnCapture.Value;
        if (req.FlagEndOnAll.HasValue) FlagEndOnAll = req.FlagEndOnAll.Value;
        if (req.FlagResetOnCapture.HasValue) FlagResetOnCapture = req.FlagResetOnCapture.Value;
        if (req.OpenPagesFromLobby.HasValue) OpenPagesFromLobby = req.OpenPagesFromLobby.Value;
        if (req.OpenPagesFromDashboard.HasValue) OpenPagesFromDashboard = req.OpenPagesFromDashboard.Value;
        OnStateChanged?.Invoke();
    }

    // ── Admin Password ──

    public bool HasPassword()
    {
        return _adminPassword != null;
    }

    public bool ValidatePlayer(int playerId)
    {
#if DEBUG
        using var _ = DebugLog.Scope(nameof(ValidatePlayer), $"playerId={playerId}");
#endif
        var result = _players.ContainsKey(playerId);
#if DEBUG
        DebugLog.Info(nameof(ValidatePlayer), $"playerId={playerId} => {result}");
#endif
        return result;
    }

    public bool ValidatePassword(string? password)
    {
        if (_adminPassword == null) return true; // no password set
        if (string.IsNullOrEmpty(password)) return false;
        // Accept both raw and pre-hashed passwords
        string toCheck = password.Length == 64 && password.All(c => "0123456789abcdef".Contains(c))
            ? password
            : ComputeSha256Raw(password);
        return string.Equals(toCheck, _adminPassword, StringComparison.Ordinal);
    }

    public void SetPassword(string newPassword)
    {
        if (string.IsNullOrEmpty(newPassword))
        {
            _adminPassword = null;
        }
        else
        {
            // Always store as hash
            _adminPassword = newPassword.Length == 64 && newPassword.All(c => "0123456789abcdef".Contains(c))
                ? newPassword
                : ComputeSha256Raw(newPassword);
        }
    }

    private static string ComputeSha256Raw(string input)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(input);
        using var sha = System.Security.Cryptography.SHA256.Create();
        var hash = sha.ComputeHash(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    // ── Card Management ──

    public List<NfcCardEntry> GetCards()
    {
        lock (_lock) { return new List<NfcCardEntry>(_cards); }
    }

    /// <summary>Get cards scanned by a specific player.</summary>
    public List<NfcCardEntry> GetCardsByPlayer(int playerId)
    {
#if DEBUG
        using var _ = DebugLog.Scope(nameof(GetCardsByPlayer), $"playerId={playerId}");
#endif
        lock (_lock)
        {
            var result = _cards.Where(c => c.ScannedByPlayerId == playerId).ToList();
#if DEBUG
            DebugLog.Info(nameof(GetCardsByPlayer), $"Found {result.Count} cards for playerId={playerId}");
#endif
            return result;
        }
    }

    public int GetCardVersion()
    {
        lock (_lock) { return _cardVersion; }
    }

    public int GetFetchCardsVersion()
    {
        lock (_lock) { return _fetchCardsVersion; }
    }

    /// <summary>Increment card version to force phone sync.</summary>
    public void PushCards()
    {
#if DEBUG
        using var _ = DebugLog.Scope(nameof(PushCards));
        DebugLog.Data(nameof(PushCards), "OldVersion", _cardVersion);
#endif
        lock (_lock) { _cardVersion++; }
        OnStateChanged?.Invoke();
#if DEBUG
        DebugLog.Info(nameof(PushCards), $"Version incremented to {_cardVersion}");
#endif
    }

    /// <summary>Increment fetch version to ask phones to send their cards.</summary>
    public void RequestFetchCards()
    {
        lock (_lock) { _fetchCardsVersion++; }
        OnStateChanged?.Invoke();
    }

    /// <summary>Sync cards from a phone's local settings.</summary>
    public void SyncPlayerCards(int playerId, string playerName, List<NfcCardEntry> cardsToSync)
    {
        lock (_lock)
        {
            bool changed = false;
            foreach (var c in cardsToSync)
            {
                if (string.IsNullOrWhiteSpace(c.Id)) continue;
                var normUid = c.Id.Trim().ToUpperInvariant();
                
                var existing = _cards.FirstOrDefault(x => x.Id.Equals(normUid, StringComparison.OrdinalIgnoreCase));
                if (existing != null)
                {
                    // If the card exists, we can optionally update its ScannedByPlayerId and Team based on the phone's local data
                    if (existing.ScannedByPlayerId != playerId)
                    {
                        existing.ScannedByPlayerId = playerId;
                        existing.Team = c.Team;
                        existing.Name = string.IsNullOrWhiteSpace(c.Name) ? $"Scanned by {playerName}" : c.Name;
                        changed = true;
                    }
                }
                else
                {
                    _cards.Add(new NfcCardEntry
                    {
                        Name = string.IsNullOrWhiteSpace(c.Name) ? $"Scanned by {playerName}" : c.Name,
                        Id = normUid,
                        Team = c.Team,
                        ScannedByPlayerId = playerId
                    });
                    changed = true;
                }
            }
            if (changed)
            {
                _cardVersion++;
                OnStateChanged?.Invoke();
            }
        }
    }

    /// <summary>Phone registers a scanned NFC card. Adds to server list if new.</summary>
    public CardRegisterResult RegisterScannedCard(string uid, int playerId, string playerName)
    {
#if DEBUG
        using var _ = DebugLog.Scope(nameof(RegisterScannedCard), $"uid={uid}, playerId={playerId}, playerName={playerName}");
#endif
        lock (_lock)
        {
            if (string.IsNullOrWhiteSpace(uid))
            {
#if DEBUG
                DebugLog.Warn(nameof(RegisterScannedCard), "Empty UID");
#endif
                return new CardRegisterResult { Success = false, Message = "UID vuoto" };
            }

            var normUid = uid.Trim().ToUpperInvariant();

            if (_cards.Any(c => c.Id.Equals(normUid, StringComparison.OrdinalIgnoreCase)))
            {
#if DEBUG
                DebugLog.Info(nameof(RegisterScannedCard), $"Card already exists: {normUid}");
#endif
                return new CardRegisterResult { Success = true, Message = "Carta già presente", CardId = normUid };
            }

            // Auto-assign name from player, team = 0 (neutral), track who scanned it
            _cards.Add(new NfcCardEntry
            {
                Name = $"Scanned by {playerName}",
                Id = normUid,
                Team = 0,
                ScannedByPlayerId = playerId
            });
            _cardVersion++;
            OnStateChanged?.Invoke();

#if DEBUG
            DebugLog.Info(nameof(RegisterScannedCard), $"New card registered: {normUid} by playerId={playerId} (version={_cardVersion})");
#endif
            return new CardRegisterResult { Success = true, Message = "Carta registrata", CardId = normUid };
        }
    }

    public bool AddCard(string name, string id, int team)
    {
        lock (_lock)
        {
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(id))
                return false;
            if (_cards.Any(c => c.Id.Equals(id, StringComparison.OrdinalIgnoreCase)))
                return false; // duplicate
            _cards.Add(new NfcCardEntry { Name = name.Trim(), Id = id.Trim().ToUpperInvariant(), Team = team });
            _cardVersion++;
        }
        OnStateChanged?.Invoke();
        return true;
    }

    public bool RemoveCard(string id)
    {
        lock (_lock)
        {
            var removed = _cards.RemoveAll(c => c.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
            if (removed > 0) _cardVersion++;
        }
        OnStateChanged?.Invoke();
        return true;
    }

    public bool UpdateCardTeam(string id, int team)
    {
        lock (_lock)
        {
            var card = _cards.FirstOrDefault(c => c.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
            if (card == null) return false;
            card.Team = team;
            _cardVersion++;
        }
        OnStateChanged?.Invoke();
        return true;
    }

    public void ClearCards()
    {
        lock (_lock) { _cards.Clear(); _cardVersion++; }
        OnStateChanged?.Invoke();
    }

    /// <summary>
    /// Validates a scanned NFC UID against the card list for the given team.
    /// Returns the card if found and team matches (or team==0 for any).
    /// </summary>
    public NfcCardEntry? ValidateNfcCard(string uid, int team)
    {
        lock (_lock)
        {
            return _cards.FirstOrDefault(c =>
                c.Id.Equals(uid, StringComparison.OrdinalIgnoreCase) &&
                (team == 0 || c.Team == team));
        }
    }

    // ── Flag Ownership (Cattura Bandiera) ──

    private void InitializeFlagOwnership()
    {
        lock (_lock)
        {
            _flagOwnership.Clear();
            _virginFlags.Clear();

            List<NfcCardEntry> cardsCopy;
            cardsCopy = new List<NfcCardEntry>(_cards);

            if (FlagType == "sparsa")
            {
                // Sparsa: all cards are neutral (team=0), scattered around
                // Ownership starts as 0 (neutral) until scanned
                foreach (var card in cardsCopy)
                {
                    _flagOwnership[card.Id] = 0;
                    _virginFlags.Add(card.Id);
                }
            }
            else
            {
                // Statica / Dinamica: each team has 1 flag in base
                // Cards with team 1-4 start owned by that team
                foreach (var card in cardsCopy)
                {
                    if (card.Team >= 1 && card.Team <= 4)
                    {
                        _flagOwnership[card.Id] = card.Team;
                        _virginFlags.Add(card.Id);
                    }
                }
            }

            _flagVersion++;
        }
    }

    /// <summary>
    /// Processes a flag scan event. Returns the result of the scan.
    /// </summary>
    public FlagScanResult ScanFlag(int playerId, string cardId)
    {
        lock (_lock)
        {
            if (Status != "in_game" || Mode != "catturabandiera")
                return new FlagScanResult { Success = false, Reason = "not_active" };

            if (!_players.TryGetValue(playerId, out var player))
                return new FlagScanResult { Success = false, Reason = "unknown_player" };

            // Check if card exists in card list
            var card = _cards.FirstOrDefault(c => c.Id.Equals(cardId, StringComparison.OrdinalIgnoreCase));
            if (card == null)
                return new FlagScanResult { Success = false, Reason = "invalid_card" };

            // Check if card is registered as a flag (in ownership map)
            if (!_flagOwnership.ContainsKey(cardId))
                return new FlagScanResult { Success = false, Reason = "not_a_flag" };

            int currentOwner = _flagOwnership[cardId];

            if (FlagType == "sparsa")
            {
                // Sparsa: scan a neutral flag → capture it for your team
                if (currentOwner == player.Team)
                    return new FlagScanResult { Success = false, Reason = "already_yours" };

                _flagOwnership[cardId] = player.Team;
                player.Flags++;

                _virginFlags.Remove(cardId);
                _flagVersion++;

                // Check if all flags captured (flag_end_on_all)
                if (FlagEndOnAll && FlagTarget > 0)
                {
                    int teamFlags = _players.Values.Where(p => p.Team == player.Team).Sum(p => p.Flags);
                    if (teamFlags >= FlagTarget)
                    {
                        // End game - this team wins
                        return new FlagScanResult
                        {
                            Success = true,
                            Stolen = currentOwner != 0,
                            PreviousOwner = currentOwner,
                            GameEnded = true,
                            WinnerTeam = player.Team
                        };
                    }
                }

                return new FlagScanResult
                {
                    Success = true,
                    Stolen = currentOwner != 0,
                    PreviousOwner = currentOwner,
                    NewOwner = player.Team
                };
            }
            else if (FlagType == "statica")
            {
                // Statica: can only steal "virgin" flags from other teams
                if (currentOwner == player.Team)
                    return new FlagScanResult { Success = false, Reason = "already_yours" };

                if (currentOwner < 1 || currentOwner > 4)
                    return new FlagScanResult { Success = false, Reason = "neutral_flag" };

                // Check virginity: only virgin flags can be stolen
                if (!_virginFlags.Contains(cardId))
                    return new FlagScanResult { Success = false, Reason = "not_virgin" };

                // Steal the flag
                int previousOwner = currentOwner;
                _flagOwnership[cardId] = player.Team;
                _virginFlags.Remove(cardId);
                player.Flags++;

                _flagVersion++;

                // Check if all virgin flags stolen (flag_end_on_all)
                if (FlagEndOnAll && _virginFlags.Count == 0)
                {
                    return new FlagScanResult
                    {
                        Success = true,
                        Stolen = true,
                        PreviousOwner = previousOwner,
                        GameEnded = true,
                        WinnerTeam = player.Team
                    };
                }

                return new FlagScanResult
                {
                    Success = true,
                    Stolen = true,
                    PreviousOwner = previousOwner,
                    NewOwner = player.Team
                };
            }
            else if (FlagType == "dinamica")
            {
                // Dinamica: can steal any flag, even from other teams
                if (currentOwner == player.Team)
                    return new FlagScanResult { Success = false, Reason = "already_yours" };

                if (currentOwner < 1 || currentOwner > 4)
                    return new FlagScanResult { Success = false, Reason = "neutral_flag" };

                int previousOwner = currentOwner;
                _flagOwnership[cardId] = player.Team;
                _virginFlags.Remove(cardId);
                player.Flags++;

                _flagVersion++;

                // Dinamica: only ends with timer, no flag_end_on_all

                return new FlagScanResult
                {
                    Success = true,
                    Stolen = true,
                    PreviousOwner = previousOwner,
                    NewOwner = player.Team
                };
            }

            return new FlagScanResult { Success = false, Reason = "unknown_mode" };
        }
    }

    /// <summary>Returns the current flag ownership map and version.</summary>
    public (Dictionary<string, int> ownership, int version) GetFlagOwnership()
    {
        lock (_lock)
        {
            return (new Dictionary<string, int>(_flagOwnership, StringComparer.OrdinalIgnoreCase), _flagVersion);
        }
    }

    /// <summary>Check if flag_end_on_all should trigger game end based on current state.</summary>
    public void CheckFlagEndCondition()
    {
        if (Mode != "catturabandiera" || !FlagEndOnAll) return;

        lock (_lock)
        {
            if (FlagType == "sparsa" && FlagTarget > 0)
            {
                // Check if any team has reached the target
                foreach (var teamGroup in _players.Values.Where(p => p.Team >= 1 && p.Team <= 4).GroupBy(p => p.Team))
                {
                    int teamFlags = teamGroup.Sum(p => p.Flags);
                    if (teamFlags >= FlagTarget)
                    {
                        EndGame();
                        return;
                    }
                }
            }
            else if (FlagType == "statica")
            {
                // Game ends when all virgin flags are stolen
                if (_virginFlags.Count == 0)
                {
                    EndGame();
                    return;
                }
            }
        }
    }

    private void SaveGameResults()
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var result = new GameResult
            {
                StartedAt = _gameStartTime ?? DateTime.UtcNow.AddMinutes(-TimeMinutes),
                EndedAt = DateTime.UtcNow,
                Mode = Mode,
                DurationMinutes = TimeMinutes,
                PlayerCount = _players.Count,
                Valid = EndReason != "emergency_stop",
                EndReason = EndReason,
                PlayerData = EndReason == "emergency_stop"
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
        catch { /* Don't crash on save failure */ }
    }

    public void Dispose()
    {
        _gameTimer?.Dispose();
        _heartbeatCheckTimer?.Dispose();
    }
}

public class BombDefuseResult
{
    public bool Success { get; set; }
    public string Reason { get; set; } = "";
}

public class CardRegisterResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = "";
    public string CardId { get; set; } = "";
}

public class FlagScanResult
{
    public bool Success { get; set; }
    public string Reason { get; set; } = "";
    public bool Stolen { get; set; }
    public int PreviousOwner { get; set; }
    public int NewOwner { get; set; }
    public bool GameEnded { get; set; }
    public int WinnerTeam { get; set; }
}
