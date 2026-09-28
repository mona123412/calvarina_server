using System.Text.Json;
using CalvarinaServer.Data;
using CalvarinaServer.Models;
using CalvarinaServer.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>();
builder.Services.AddSingleton<GameStateManager>();

var app = builder.Build();

// Ensure DB is created and EF is ready
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    EnsureGameResultsSchema(db);
}

// Listen on all interfaces so clients on the network can connect
app.Urls.Clear();
app.Urls.Add("http://0.0.0.0:5000");

app.UseDefaultFiles();
app.UseStaticFiles();

// ══════════════════════════════════════════════
//  CLIENT API ENDPOINTS
// ══════════════════════════════════════════════

// POST /api/register
app.MapPost("/api/register", (RegisterRequest req, GameStateManager game) =>
{
    if (string.IsNullOrWhiteSpace(req.Name))
        return Results.BadRequest(new RegisterErrResponse { Success = false, Error = "Nome mancante." });

    int id = game.AddPlayer(req.Name.Trim(), req.Team);
    if (id < 0)
        return Results.BadRequest(new RegisterErrResponse { Success = false, Error = game.RegisterError(id) });

    return Results.Ok(new RegisterResponse { Id = id });
});

// GET /api/status
app.MapGet("/api/status", (GameStateManager game) =>
{
    return Results.Ok(game.GetStatus());
});

// GET /api/players
app.MapGet("/api/players", (GameStateManager game) =>
{
    return Results.Ok(new PlayersListResponse { Players = game.GetPlayers() });
});

// POST /api/ready
app.MapPost("/api/ready", (PlayerActionRequest req, GameStateManager game) =>
{
    bool ok = game.ToggleReady(req.PlayerId);
    return ok
        ? Results.Ok(new ApiResponse { Success = true })
        : Results.BadRequest(new ApiResponse { Success = false });
});

// POST /api/heartbeat
app.MapPost("/api/heartbeat", (PlayerActionRequest req, GameStateManager game) =>
{
    bool ok = game.Heartbeat(req.PlayerId);
    return ok
        ? Results.Ok(new ApiResponse { Success = true })
        : Results.BadRequest(new ApiResponse { Success = false });
});

// POST /api/leave
app.MapPost("/api/leave", (PlayerActionRequest req, GameStateManager game) =>
{
    bool ok = game.RemovePlayer(req.PlayerId);
    return ok
        ? Results.Ok(new ApiResponse { Success = true })
        : Results.Ok(new ApiResponse { Success = false });
});

// POST /api/score — record a scoring event for a player (death, flag, etc.)
app.MapPost("/api/score", (ScoreRequest req, GameStateManager game) =>
{
    bool ok = game.AddScore(req.PlayerId, req.Amount);
    return ok
        ? Results.Ok(new ApiResponse { Success = true })
        : Results.BadRequest(new ApiResponse { Success = false });
});

// GET /api/scores — current per-player scores
app.MapGet("/api/scores", (GameStateManager game) =>
{
    return Results.Ok(new { scores = game.GetScores() });
});

// POST /api/dominio/claim — a phone claims the target for dominio mode
app.MapPost("/api/dominio/claim", (ClaimDominioRequest req, GameStateManager game) =>
{
    bool ok = game.ClaimDominio(req.PlayerId, req.Team);
    return ok
        ? Results.Ok(new ApiResponse { Success = true })
        : Results.BadRequest(new ApiResponse { Success = false });
});

// POST /api/bomb/defuse — a phone submits the defuse code
app.MapPost("/api/bomb/defuse", (DefuseRequest req, GameStateManager game) =>
{
    var res = game.TryDefuse(req.PlayerId, req.Code);
    if (res.Success)
        return Results.Ok(new { success = true });
    return Results.BadRequest(new { success = false, reason = res.Reason });
});

// GET /api/results — current (or latest) game results
app.MapGet("/api/results", (GameStateManager game) =>
{
    return Results.Ok(game.GetResults());
});

// ══════════════════════════════════════════════
//  ADMIN / HOST API ENDPOINTS
//  (no auth for now — solo rete locale)
// ══════════════════════════════════════════════

// POST /api/admin/settings — update game settings
app.MapPost("/api/admin/settings", (AdminSettingsRequest req, GameStateManager game) =>
{
    game.UpdateSettings(req);
    return Results.Ok(game.GetStatus());
});

// POST /api/admin/start — operator presses start -> waiting phase (if >=2 squads)
app.MapPost("/api/admin/start", (StartGameRequest? req, GameStateManager game) =>
{
    string error = game.StartWaiting();
    if (error.Length > 0)
        return Results.BadRequest(new { success = false, error });
    return Results.Ok(game.GetStatus());
});

// POST /api/admin/cancel — operator cancels the waiting phase
app.MapPost("/api/admin/cancel", (GameStateManager game) =>
{
    game.CancelWaiting();
    return Results.Ok(game.GetStatus());
});

// POST /api/admin/pause — pause the game
app.MapPost("/api/admin/pause", (GameStateManager game) =>
{
    game.PauseGame();
    return Results.Ok(game.GetStatus());
});

// POST /api/admin/resume — resume the game
app.MapPost("/api/admin/resume", (GameStateManager game) =>
{
    game.ResumeGame();
    return Results.Ok(game.GetStatus());
});

// POST /api/admin/end — end the game now (valid results)
app.MapPost("/api/admin/end", (GameStateManager game) =>
{
    game.EndGame();
    return Results.Ok(game.GetStatus());
});

// POST /api/admin/stop — emergency stop (NULL results)
app.MapPost("/api/admin/stop", (GameStateManager game) =>
{
    game.EmergencyStop();
    return Results.Ok(game.GetStatus());
});

// POST /api/admin/dominio — set the dominating team from the operator
app.MapPost("/api/admin/dominio", (ClaimDominioRequest req, GameStateManager game) =>
{
    game.SetDominioTeam(req.Team);
    return Results.Ok(game.GetStatus());
});

// POST /api/admin/kick — operator removes a player from the game
app.MapPost("/api/admin/kick", (PlayerActionRequest req, GameStateManager game) =>
{
    bool ok = game.RemovePlayer(req.PlayerId);
    return ok
        ? Results.Ok(new ApiResponse { Success = true })
        : Results.BadRequest(new ApiResponse { Success = false });
});

// POST /api/admin/results_ok — phones confirmed results, return to lobby
app.MapPost("/api/admin/results_ok", (GameStateManager game) =>
{
    if (game.Status == "results")
    {
        game.ReturnToLobby();
        return Results.Ok(game.GetStatus());
    }
    return Results.Ok(game.GetStatus());
});

// GET /api/admin/games — list past game results
app.MapGet("/api/admin/games", (AppDbContext db) =>
{
    return Results.Ok(db.GameResults.OrderByDescending(g => g.EndedAt).ToList());
});

// GET /api/admin/games/{id} — single game result
app.MapGet("/api/admin/games/{id}", (int id, AppDbContext db) =>
{
    var game = db.GameResults.FirstOrDefault(g => g.Id == id);
    return game == null
        ? Results.NotFound()
        : Results.Ok(game);
});

// ── Admin Password Endpoints ──

// POST /api/admin/password/validate — validate admin password
app.MapPost("/api/admin/password/validate", (AdminPasswordRequest req, GameStateManager game) =>
{
    bool valid = game.ValidatePassword(req.Password);
    return Results.Ok(new { valid });
});

// GET /api/admin/password/status — check if a password is set
app.MapGet("/api/admin/password/status", (GameStateManager game) =>
{
    return Results.Ok(new { has_password = game.HasPassword() });
});

// POST /api/player/validate — phone validates its player ID with server
app.MapPost("/api/player/validate", (PlayerActionRequest req, GameStateManager game) =>
{
#if DEBUG
    DebugLog.Info("POST /api/player/validate", $"playerId={req.PlayerId}");
#endif
    bool valid = game.ValidatePlayer(req.PlayerId);
    if (!valid)
    {
#if DEBUG
        DebugLog.Info("POST /api/player/validate", "INVALID -> player_not_found");
#endif
        return Results.Ok(new { valid = false, reason = "player_not_found" });
    }
    var player = game.GetPlayers().FirstOrDefault(p => p.Id == req.PlayerId);
#if DEBUG
    DebugLog.Info("POST /api/player/validate", $"VALID -> name={player?.Name}, team={player?.Team}");
#endif
    return Results.Ok(new { valid = true, name = player?.Name, team = player?.Team });
});

// POST /api/admin/password/set — set/change admin password
app.MapPost("/api/admin/password/set", (AdminPasswordSetRequest req, GameStateManager game) =>
{
    if (!game.ValidatePassword(req.CurrentPassword))
        return Results.BadRequest(new { success = false, error = "Password attuale errata." });
    game.SetPassword(req.NewPassword);
    return Results.Ok(new { success = true });
});

// ── Card Management Endpoints ──

// GET /api/admin/cards — list all cards
app.MapGet("/api/admin/cards", (GameStateManager game) =>
{
    return Results.Ok(new CardsResponse
    {
        Version = game.GetCardVersion(),
        Cards = game.GetCards()
    });
});

// POST /api/admin/cards/add — add a card
app.MapPost("/api/admin/cards/add", (CardAddRequest req, GameStateManager game) =>
{
    bool ok = game.AddCard(req.Name, req.Id, req.Team);
    return ok
        ? Results.Ok(new { success = true, version = game.GetCardVersion() })
        : Results.BadRequest(new { success = false, error = "Carta già presente o dati non validi." });
});

// POST /api/admin/cards/remove — remove a card
app.MapPost("/api/admin/cards/remove", (CardRemoveRequest req, GameStateManager game) =>
{
    game.RemoveCard(req.Id);
    return Results.Ok(new { success = true, version = game.GetCardVersion() });
});

// POST /api/admin/cards/update-team — update card team assignment
app.MapPost("/api/admin/cards/update-team", (CardUpdateTeamRequest req, GameStateManager game) =>
{
    bool ok = game.UpdateCardTeam(req.Id, req.Team);
    return ok
        ? Results.Ok(new { success = true, version = game.GetCardVersion() })
        : Results.BadRequest(new { success = false, error = "Carta non trovata." });
});

// POST /api/admin/cards/clear — clear all cards
app.MapPost("/api/admin/cards/clear", (GameStateManager game) =>
{
    game.ClearCards();
    return Results.Ok(new { success = true, version = game.GetCardVersion() });
});

// POST /api/nfc/validate — validate an NFC card UID
app.MapPost("/api/nfc/validate", (NfcValidateRequest req, GameStateManager game) =>
{
#if DEBUG
    DebugLog.Info("POST /api/nfc/validate", $"uid={req.Uid}, team={req.Team}");
#endif
    var card = game.ValidateNfcCard(req.Uid, req.Team);
    if (card != null)
    {
#if DEBUG
        DebugLog.Info("POST /api/nfc/validate", $"VALID: {card.Name} (team={card.Team})");
#endif
        return Results.Ok(new NfcValidateResponse { Valid = true, CardName = card.Name, CardTeam = card.Team });
    }
#if DEBUG
    DebugLog.Info("POST /api/nfc/validate", "INVALID");
#endif
    return Results.Ok(new NfcValidateResponse { Valid = false });
});

// POST /api/cards/scan — phone registers a scanned NFC card
app.MapPost("/api/cards/scan", (CardScanRequest req, GameStateManager game) =>
{
#if DEBUG
    DebugLog.Info("POST /api/cards/scan", $"playerId={req.PlayerId}, uid={req.Uid}");
#endif
    // Need to get player name from player ID
    var players = game.GetPlayers();
    var player = players.FirstOrDefault(p => p.Id == req.PlayerId);
    var playerName = player?.Name ?? "Unknown";
    
    var result = game.RegisterScannedCard(req.Uid, req.PlayerId, playerName);
#if DEBUG
    DebugLog.Info("POST /api/cards/scan", $"result={result.Success}, msg={result.Message}");
#endif
    return Results.Ok(new CardRegisterResponse
    {
        Success = result.Success,
        Message = result.Message,
        CardId = result.CardId
    });
});

// ── Flag Scan Endpoints (Cattura Bandiera) ──

// POST /api/flag/scan — phone reports scanning a flag card
app.MapPost("/api/flag/scan", (FlagScanRequest req, GameStateManager game) =>
{
    var result = game.ScanFlag(req.PlayerId, req.CardId);
    if (!result.Success)
        return Results.Ok(new FlagScanResponse { Success = false, Reason = result.Reason });

    var response = new FlagScanResponse
    {
        Success = true,
        Stolen = result.Stolen,
        PreviousOwner = result.PreviousOwner,
        NewOwner = result.NewOwner,
        GameEnded = result.GameEnded,
        WinnerTeam = result.WinnerTeam
    };

    // If game ended due to flag capture, end it
    if (result.GameEnded && result.WinnerTeam > 0)
    {
        game.EndGame();
    }

    // Check flag_end_on_all condition after each scan
    game.CheckFlagEndCondition();

    return Results.Ok(response);
});

// GET /api/flag/ownership — get current flag ownership map and version
app.MapGet("/api/flag/ownership", (GameStateManager game) =>
{
    var (ownership, version) = game.GetFlagOwnership();
    return Results.Ok(new { version, ownership });
});

// ── Push Cards to Phones ──
// POST /api/admin/cards/push — trigger all phones to sync cards (phones poll for changes)
// The sync happens via polling: phones check /api/status card_version and fetch /api/admin/cards if needed.
app.MapPost("/api/admin/cards/push", (GameStateManager game) =>
{
#if DEBUG
    DebugLog.Info("POST /api/admin/cards/push", $"oldVersion={game.GetCardVersion()}");
#endif
    // Increment card version to force phones to re-fetch
    game.PushCards();
    var newVersion = game.GetCardVersion();
#if DEBUG
    DebugLog.Info("POST /api/admin/cards/push", $"newVersion={newVersion}");
#endif
    return Results.Ok(new { success = true, version = newVersion });
});

// POST /api/admin/cards/fetch - trigger all phones to send their local cards to the server
app.MapPost("/api/admin/cards/fetch", (GameStateManager game) =>
{
#if DEBUG
    DebugLog.Info("POST /api/admin/cards/fetch", "");
#endif
    game.RequestFetchCards();
    return Results.Ok(new { success = true, fetch_version = game.GetFetchCardsVersion() });
});

// POST /api/cards/sync - phones upload their local cards to the server
app.MapPost("/api/cards/sync", (CardsSyncRequest req, GameStateManager game) =>
{
#if DEBUG
    DebugLog.Info("POST /api/cards/sync", $"playerId={req.PlayerId}, cardsCount={req.Cards?.Count ?? 0}");
#endif
    var players = game.GetPlayers();
    var player = players.FirstOrDefault(p => p.Id == req.PlayerId);
    var playerName = player?.Name ?? "Unknown";

    if (req.Cards != null && req.Cards.Any())
    {
        game.SyncPlayerCards(req.PlayerId, playerName, req.Cards);
    }
    return Results.Ok(new { success = true });
});

// GET /api/admin/cards/player/{playerId} — get cards scanned by a specific player
app.MapGet("/api/admin/cards/player/{playerId:int}", (int playerId, GameStateManager game) =>
{
#if DEBUG
    DebugLog.Info("GET /api/admin/cards/player/{playerId}", $"playerId={playerId}");
#endif
    var cards = game.GetCardsByPlayer(playerId);
#if DEBUG
    DebugLog.Info("GET /api/admin/cards/player/{playerId}", $"found {cards.Count} cards");
#endif
    return Results.Ok(new { playerId, cards });
});

// DEBUG: GET /api/admin/cards/debug — all cards with ScannedByPlayerId
app.MapGet("/api/admin/cards/debug", (GameStateManager game) =>
{
#if DEBUG
    DebugLog.Info("GET /api/admin/cards/debug", "");
#endif
    var cards = game.GetCards();
    var players = game.GetPlayers();
#if DEBUG
    DebugLog.Info("GET /api/admin/cards/debug", $"cards={cards.Count}, players={players.Count}");
#endif
    return Results.Ok(new { cards, players });
});

app.MapGet("/", () => Results.Redirect("/admin/index.html"));

// URL senza estensione della pagina di controllo Dominio (comodo da raggiungere)
app.MapGet("/admin/dominio", () => Results.Redirect("/admin/dominio.html"));

// URL comodo per la dashboard
app.MapGet("/admin/dashboard", () => Results.Redirect("/admin/dashboard.html"));

// URL comodo per la pagina di gioco
app.MapGet("/admin/play", () => Results.Redirect("/admin/play.html"));

// URL comodo per le impostazioni
app.MapGet("/admin/settings", () => Results.Redirect("/admin/settings.html"));

// Legacy redirect: vecchio /admin ora va alla nuova index
app.MapGet("/admin", () => Results.Redirect("/admin/index.html"));

// Lightweight schema migration for the GameResults table.
// EnsureCreated() does not alter an existing DB file, so any column added
// after the DB was first created must be added here (SQLite ALTER TABLE ADD COLUMN).
static void EnsureGameResultsSchema(AppDbContext db)
{
    var columns = new System.Collections.Generic.HashSet<string>();
    using (var cmd = db.Database.GetDbConnection().CreateCommand())
    {
        cmd.CommandText = "PRAGMA table_info(GameResults)";
        if (cmd.Connection.State != System.Data.ConnectionState.Open)
            cmd.Connection.Open();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            columns.Add(reader.GetString(1)); // column "name" is index 1
    }

    if (!columns.Contains("Valid"))
        db.Database.ExecuteSqlRaw("ALTER TABLE GameResults ADD COLUMN Valid INTEGER NOT NULL DEFAULT 1");
    if (!columns.Contains("EndReason"))
        db.Database.ExecuteSqlRaw("ALTER TABLE GameResults ADD COLUMN EndReason TEXT NOT NULL DEFAULT 'timer'");
}

app.Run();
