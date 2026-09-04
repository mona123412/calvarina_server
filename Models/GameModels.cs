using System.Text.Json.Serialization;

namespace CalvarinaServer.Models;

// ── API Request/Response Models ──

public class RegisterRequest
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("team")]
    public int Team { get; set; }
}

public class RegisterResponse
{
    [JsonPropertyName("id")]
    public int Id { get; set; }
}

public class RegisterErrResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("error")]
    public string Error { get; set; } = "";
}

public class PlayerActionRequest
{
    [JsonPropertyName("player_id")]
    public int PlayerId { get; set; }
}

public class ApiResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }
}

public class GameStatusResponse
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = "lobby";

    [JsonPropertyName("mode")]
    public string Mode { get; set; } = "";

    [JsonPropertyName("player_count")]
    public int PlayerCount { get; set; }

    [JsonPropertyName("max_players")]
    public int MaxPlayers { get; set; } = 16;

    [JsonPropertyName("time_left_sec")]
    public int TimeLeftSec { get; set; }

    [JsonPropertyName("teams")]
    public bool Teams { get; set; } = true;

    [JsonPropertyName("joinable")]
    public bool Joinable { get; set; } = true;

    [JsonPropertyName("require_ready")]
    public bool RequireReady { get; set; } = true;

    [JsonPropertyName("remote_pause")]
    public bool RemotePause { get; set; }

    [JsonPropertyName("countdown")]
    public int Countdown { get; set; }

    [JsonPropertyName("countdown_start_ms")]
    public long CountdownStartMs { get; set; }

    [JsonPropertyName("game_start_ms")]
    public long GameStartMs { get; set; }

    [JsonPropertyName("time_minutes")]
    public int TimeMinutes { get; set; } = 10;

    [JsonPropertyName("dominio_team")]
    public int DominioTeam { get; set; }

    [JsonPropertyName("bomb_defuse_code")]
    public string BombDefuseCode { get; set; } = "";

    [JsonPropertyName("end_reason")]
    public string EndReason { get; set; } = "";
}

public class PlayerResponse
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("team")]
    public int Team { get; set; }

    [JsonPropertyName("connected")]
    public bool Connected { get; set; }

    [JsonPropertyName("ready")]
    public bool Ready { get; set; }

    [JsonPropertyName("score")]
    public int Score { get; set; }
}

public class ScoreRequest
{
    [JsonPropertyName("player_id")]
    public int PlayerId { get; set; }

    [JsonPropertyName("amount")]
    public int Amount { get; set; }
}

public class ClaimDominioRequest
{
    [JsonPropertyName("player_id")]
    public int PlayerId { get; set; }

    [JsonPropertyName("team")]
    public int Team { get; set; }
}

public class DefuseRequest
{
    [JsonPropertyName("player_id")]
    public int PlayerId { get; set; }

    [JsonPropertyName("code")]
    public string Code { get; set; } = "";
}

// ── End-of-game results ──

public class TeamResult
{
    [JsonPropertyName("team")]
    public int Team { get; set; }

    [JsonPropertyName("team_name")]
    public string TeamName { get; set; } = "";

    [JsonPropertyName("deaths")]
    public int Deaths { get; set; }

    [JsonPropertyName("flags")]
    public int Flags { get; set; }

    [JsonPropertyName("held_seconds")]
    public long HeldSeconds { get; set; }

    [JsonPropertyName("result")]
    public string Result { get; set; } = ""; // "vittoria" | "sconfitta" | "pareggio" | ""

    [JsonPropertyName("score")]
    public int Score { get; set; }

    [JsonPropertyName("winner")]
    public bool Winner { get; set; }
}

public class PlayerResultItem
{
    [JsonPropertyName("player_id")]
    public int PlayerId { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("team")]
    public int Team { get; set; }

    [JsonPropertyName("score")]
    public int Score { get; set; }

    [JsonPropertyName("result")]
    public string Result { get; set; } = "";
}

public class GameResultsResponse
{
    [JsonPropertyName("valid")]
    public bool Valid { get; set; }

    [JsonPropertyName("mode")]
    public string Mode { get; set; } = "";

    [JsonPropertyName("end_reason")]
    public string EndReason { get; set; } = ""; // "timer" | "defused" | "emergency_stop"

    [JsonPropertyName("defuse_time_sec")]
    public int DefuseTimeSec { get; set; }

    [JsonPropertyName("winner_team")]
    public int WinnerTeam { get; set; }

    [JsonPropertyName("teams")]
    public List<TeamResult> Teams { get; set; } = new();

    [JsonPropertyName("players")]
    public List<PlayerResultItem> Players { get; set; } = new();
}

public class PlayersListResponse
{
    [JsonPropertyName("players")]
    public List<PlayerResponse> Players { get; set; } = new();
}

// ── Admin/Game Control Models ──

public class AdminSettingsRequest
{
    [JsonPropertyName("mode")]
    public string? Mode { get; set; }

    [JsonPropertyName("max_players")]
    public int? MaxPlayers { get; set; }

    [JsonPropertyName("time_minutes")]
    public int? TimeMinutes { get; set; }

    [JsonPropertyName("teams")]
    public bool? Teams { get; set; }

    [JsonPropertyName("joinable")]
    public bool? Joinable { get; set; }

    [JsonPropertyName("require_ready")]
    public bool? RequireReady { get; set; }

    [JsonPropertyName("remote_pause")]
    public bool? RemotePause { get; set; }
}

public class StartGameRequest
{
    [JsonPropertyName("mode")]
    public string Mode { get; set; } = "deathmatch";

    [JsonPropertyName("time_minutes")]
    public int TimeMinutes { get; set; } = 10;
}
