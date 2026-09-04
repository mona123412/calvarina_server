using System.Collections.Concurrent;
using System.Text.Json;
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

        OnStateChanged?.Invoke();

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
        return new GameStatusResponse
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
            EndReason = EndReason
        };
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
        OnStateChanged?.Invoke();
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
