using System.Text.Json.Serialization;
using CalvarinaServer.Services;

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

    // Cattura Bandiera settings
    [JsonPropertyName("flag_use_nfc")]
    public bool FlagUseNfc { get; set; }

    [JsonPropertyName("flag_type")]
    public string FlagType { get; set; } = "statica";

    [JsonPropertyName("flag_target")]
    public int FlagTarget { get; set; }

    [JsonPropertyName("flag_stop_on_capture")]
    public bool FlagStopOnCapture { get; set; }

    [JsonPropertyName("flag_end_on_all")]
    public bool FlagEndOnAll { get; set; }

    [JsonPropertyName("flag_reset_on_capture")]
    public bool FlagResetOnCapture { get; set; }

    // Flag ownership (runtime, catturabandiera)
    [JsonPropertyName("flag_version")]
    public int FlagVersion { get; set; }

    [JsonPropertyName("flag_ownership")]
    public Dictionary<string, int>? FlagOwnership { get; set; }

    // Card version (for sync)
    [JsonPropertyName("card_version")]
    public int CardVersion { get; set; }

    [JsonPropertyName("fetch_cards_version")]
    public int FetchCardsVersion { get; set; }

    // Page access settings
    [JsonPropertyName("open_pages_from_lobby")]
    public bool OpenPagesFromLobby { get; set; }

    [JsonPropertyName("open_pages_from_dashboard")]
    public bool OpenPagesFromDashboard { get; set; }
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

public class FlagScanRequest
{
    [JsonPropertyName("player_id")]
    public int PlayerId { get; set; }

    [JsonPropertyName("card_id")]
    public string CardId { get; set; } = "";
}

public class CardScanRequest
{
    [JsonPropertyName("player_id")]
    public int PlayerId { get; set; }

    [JsonPropertyName("player_name")]
    public string PlayerName { get; set; } = "";

    [JsonPropertyName("uid")]
    public string Uid { get; set; } = "";
}

public class CardRegisterResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = "";

    [JsonPropertyName("card_id")]
    public string CardId { get; set; } = "";
}

public class FlagScanResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("reason")]
    public string Reason { get; set; } = "";

    [JsonPropertyName("stolen")]
    public bool Stolen { get; set; }

    [JsonPropertyName("previous_owner")]
    public int PreviousOwner { get; set; }

    [JsonPropertyName("new_owner")]
    public int NewOwner { get; set; }

    [JsonPropertyName("game_ended")]
    public bool GameEnded { get; set; }

    [JsonPropertyName("winner_team")]
    public int WinnerTeam { get; set; }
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

    // Cattura Bandiera settings
    [JsonPropertyName("flag_use_nfc")]
    public bool? FlagUseNfc { get; set; }

    [JsonPropertyName("flag_type")]
    public string? FlagType { get; set; }

    [JsonPropertyName("flag_target")]
    public int? FlagTarget { get; set; }

    [JsonPropertyName("flag_stop_on_capture")]
    public bool? FlagStopOnCapture { get; set; }

    [JsonPropertyName("flag_end_on_all")]
    public bool? FlagEndOnAll { get; set; }

    [JsonPropertyName("flag_reset_on_capture")]
    public bool? FlagResetOnCapture { get; set; }

    // Page access settings
    [JsonPropertyName("open_pages_from_lobby")]
    public bool? OpenPagesFromLobby { get; set; }

    [JsonPropertyName("open_pages_from_dashboard")]
    public bool? OpenPagesFromDashboard { get; set; }
}

public class AdminPasswordRequest
{
    [JsonPropertyName("password")]
    public string Password { get; set; } = "";
}

public class AdminPasswordSetRequest
{
    [JsonPropertyName("current_password")]
    public string CurrentPassword { get; set; } = "";

    [JsonPropertyName("new_password")]
    public string NewPassword { get; set; } = "";
}

public class CardAddRequest
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("team")]
    public int Team { get; set; }
}

public class CardUpdateTeamRequest
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("team")]
    public int Team { get; set; }
}

public class CardRemoveRequest
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";
}

public class CardsResponse
{
    [JsonPropertyName("version")]
    public int Version { get; set; }

    [JsonPropertyName("cards")]
    public List<NfcCardEntry> Cards { get; set; } = new();
}

public class NfcValidateRequest
{
    [JsonPropertyName("uid")]
    public string Uid { get; set; } = "";

    [JsonPropertyName("team")]
    public int Team { get; set; }
}

public class NfcValidateResponse
{
    [JsonPropertyName("valid")]
    public bool Valid { get; set; }

    [JsonPropertyName("card_name")]
    public string CardName { get; set; } = "";

    [JsonPropertyName("card_team")]
    public int CardTeam { get; set; }
}

public class StartGameRequest
{
    [JsonPropertyName("mode")]
    public string Mode { get; set; } = "deathmatch";

    [JsonPropertyName("time_minutes")]
    public int TimeMinutes { get; set; } = 10;
}

public class CardsSyncRequest
{
    [JsonPropertyName("player_id")]
    public int PlayerId { get; set; }

    [JsonPropertyName("cards")]
    public List<NfcCardEntry> Cards { get; set; } = new();
}
