using System.Text.Json;
using CalvarinaServer.Data;
using CalvarinaServer.Models;
using CalvarinaServer.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Database configuration
var dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "calvarina_server");
Directory.CreateDirectory(dataDir);
var dbPath = Path.Combine(dataDir, "calvarina.db");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite($"Data Source={dbPath}"));

// GameStateManager as singleton
builder.Services.AddSingleton<GameStateManager>();

var app = builder.Build();

// Initialize GameStateManager on startup
using (var scope = app.Services.CreateScope())
{
    var game = scope.ServiceProvider.GetRequiredService<GameStateManager>();
    // Touch the instance to trigger constructor initialization
    _ = game.GetStatus();
}

// Ensure DB is created and EF is ready
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    EnsureGameResultsSchema(db);
}

// Dispose GameStateManager on shutdown
var lifetime = app.Services.GetRequiredService<Microsoft.Extensions.Hosting.IApplicationLifetime>();
lifetime.ApplicationStopping.Register(() =>
{
    using var scope = app.Services.CreateScope();
    var game = scope.ServiceProvider.GetRequiredService<GameStateManager>();
    game.Dispose();
});

// Listen on all interfaces so clients on the network can connect
app.Urls.Clear();
app.Urls.Add("http://0.0.0.0:5000");

app.UseDefaultFiles();
app.UseStaticFiles();

// Simple auth middleware for admin endpoints (except auth endpoints)
app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value?.ToLowerInvariant() ?? "";
    var isAdminApi = path.StartsWith("/api/admin/");
    var isAuthEndpoint = path.StartsWith("/api/admin/auth/");
    var isEmergencyStop = path == "/api/admin/stop"; // Allow emergency stop without admin auth
    var isStaticFile = path.StartsWith("/admin/") && (path.EndsWith(".html") || path.EndsWith(".js") || path.EndsWith(".css") || path.EndsWith(".gz"));
    var isRoot = path == "/" || path == "/admin" || path == "/admin/";

    // Allow static files, root, auth endpoints, and emergency stop without auth
    if (isStaticFile || isRoot || isAuthEndpoint || isEmergencyStop)
    {
        await next();
        return;
    }

    // Require auth for admin API endpoints
    if (isAdminApi)
    {
        var game = context.RequestServices.GetRequiredService<GameStateManager>();
        if (game.IsPasswordSet())
        {
            // Check for token in query string or header
            var token = context.Request.Query["token"].FirstOrDefault() 
                ?? context.Request.Headers["X-Admin-Token"].FirstOrDefault();
            
            if (string.IsNullOrEmpty(token) || !game.ValidateAdminToken(token))
            {
                context.Response.StatusCode = 401;
                await context.Response.WriteAsJsonAsync(new { success = false, error = "Non autorizzato. Effettua il login." });
                return;
            }
        }
    }

    await next();
});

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
app.MapGet("/api/status", (int? player_id, GameStateManager game) =>
{
    return Results.Ok(game.GetStatus(player_id ?? 0));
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
    bool ok = game.AddScore(req.PlayerId, req.Amount, req.FlagUid);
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

// POST /api/flag/code — a phone submits the non-NFC flag code (bandiera = codice server)
app.MapPost("/api/flag/code", (FlagCodeRequest req, GameStateManager game) =>
{
    var res = game.SubmitFlagCode(req.PlayerId, req.Code);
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

// GET /api/admin/settings — current game settings (mode, flags, pagine partita)
app.MapGet("/api/admin/settings", (GameStateManager game) =>
{
    return Results.Ok(game.GetStatus());
});

// POST /api/admin/settings — update game settings
app.MapPost("/api/admin/settings", (AdminSettingsRequest req, GameStateManager game) =>
{
    // Validate input
    if (req.TimeMinutes.HasValue && req.TimeMinutes.Value <= 0)
        return Results.BadRequest(new { success = false, error = "TimeMinutes deve essere > 0" });
    if (req.MaxPlayers.HasValue && req.MaxPlayers.Value < 2)
        return Results.BadRequest(new { success = false, error = "MaxPlayers deve essere >= 2" });
    if (req.FlagTarget.HasValue && req.FlagTarget.Value < 1)
        return Results.BadRequest(new { success = false, error = "FlagTarget deve essere >= 1" });
    if (req.Mode != null && !new[] { "deathmatch", "catturabandiera", "dominio", "bomb" }.Contains(req.Mode))
        return Results.BadRequest(new { success = false, error = "Mode non valido" });
    if (req.FlagType != null && !new[] { "sparsa", "statica", "dinamica" }.Contains(req.FlagType))
        return Results.BadRequest(new { success = false, error = "FlagType non valido" });

    game.UpdateSettings(req);
    return Results.Ok(game.GetStatus());
});

// POST /api/admin/start — operator presses start -> waiting phase (if >=2 squads)
app.MapPost("/api/admin/start", (StartGameRequest? req, GameStateManager game) =>
{
    if (req != null)
    {
        if (!new[] { "deathmatch", "catturabandiera", "dominio", "bomb" }.Contains(req.Mode))
            return Results.BadRequest(new { success = false, error = "Mode non valido" });
        if (req.TimeMinutes <= 0)
            return Results.BadRequest(new { success = false, error = "TimeMinutes deve essere > 0" });
    }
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

// GET /api/admin/flagcode — operator-only: non-NFC flag code (visible at the server)
app.MapGet("/api/admin/flagcode", (GameStateManager game) =>
{
    return Results.Ok(new { code = game.GetAdminFlagCode() });
});

// POST /api/flag/assign — a phone assigns the team's base flag (NFC) in the assigning phase
app.MapPost("/api/flag/assign", (FlagAssignRequest req, GameStateManager game) =>
{
    var res = game.AssignFlag(req.PlayerId, req.Uid);
    return res.Success
        ? Results.Ok(res)
        : Results.BadRequest(res);
});

// GET /api/cards?player_id= — authorized NFC cards for a player (merge + baseline)
app.MapGet("/api/cards", (int player_id, GameStateManager game) =>
{
    return Results.Ok(game.GetCardsForPlayer(player_id));
});

// POST /api/cards — a phone publishes its NFC cards to the server
app.MapPost("/api/cards", (CardsSyncRequest req, GameStateManager game) =>
{
    game.SyncPlayerCards(req.PlayerId, req.Cards);
    return Results.Ok(game.GetCardsForPlayer(req.PlayerId));
});

// POST /api/admin/cards/from_player — use one phone's cards as the baseline for everyone
app.MapPost("/api/admin/cards/from_player", (CardsSyncRequest req, GameStateManager game) =>
{
    game.SetAuthorizedCards(req.Cards ?? new List<NfcCardDto>());
    return Results.Ok(new { version = game.CardsVersion, count = game.AuthorizedCards.Count });
});

// POST /api/admin/cards/list — operator-only: full list of authorized cards
app.MapGet("/api/admin/cards", (GameStateManager game) =>
{
    return Results.Ok(new { version = game.CardsVersion, cards = game.AuthorizedCards });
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

// ══════════════════════════════════════════════
//  SETTINGS / PASSWORD API
// ══════════════════════════════════════════════

// POST /api/admin/auth/check — check if password is set
app.MapPost("/api/admin/auth/check", (GameStateManager game) =>
{
    return Results.Ok(new { has_password = game.IsPasswordSet() });
});

// POST /api/admin/auth/verify — verify password, return success
app.MapPost("/api/admin/auth/verify", (PasswordRequest req, GameStateManager game) =>
{
    bool ok = game.VerifyPassword(req.Password);
    if (ok)
    {
        var token = game.CreateAdminToken();
        return Results.Ok(new { success = true, token });
    }
    return Results.Ok(new { success = false });
});

// POST /api/admin/auth/login — verify password and get token (alias for verify)
app.MapPost("/api/admin/auth/login", (PasswordRequest req, GameStateManager game) =>
{
    bool ok = game.VerifyPassword(req.Password);
    if (ok)
    {
        var token = game.CreateAdminToken();
        return Results.Ok(new { success = true, token });
    }
    return Results.Ok(new { success = false });
});

// POST /api/admin/auth/set — set/change password
app.MapPost("/api/admin/auth/set", (PasswordSetRequest req, GameStateManager game) =>
{
    bool ok;
    if (!game.IsPasswordSet())
        ok = game.SetPasswordFirst(req.NewPassword);
    else
        ok = game.SetPassword(req.CurrentPassword, req.NewPassword);
    if (ok)
    {
        var token = game.CreateAdminToken();
        return Results.Ok(new { success = true, token });
    }
    return Results.Ok(new { success = false });
});

// ══════════════════════════════════════════════
//  CARD MANAGEMENT API
// ══════════════════════════════════════════════

// GET /api/admin/cards/all — full list with team for settings page
app.MapGet("/api/admin/cards/all", (GameStateManager game) =>
{
    return Results.Ok(new { version = game.CardsVersion, cards = game.GetAllCardsForAdmin() });
});

// POST /api/admin/cards/add — add a card manually
app.MapPost("/api/admin/cards/add", (CardAddRequest req, GameStateManager game) =>
{
    bool ok = game.AddCard(req.Name, req.Id, req.Team);
    return ok
        ? Results.Ok(new { success = true, version = game.CardsVersion })
        : Results.BadRequest(new { success = false, error = "Carta già esistente o ID vuoto." });
});

// DELETE /api/admin/cards/{id} — remove a card
app.MapDelete("/api/admin/cards/{id}", (string id, GameStateManager game) =>
{
    bool ok = game.RemoveCard(id);
    return ok
        ? Results.Ok(new { success = true, version = game.CardsVersion })
        : Results.NotFound(new { success = false });
});

// PUT /api/admin/cards/team — update card team assignment
app.MapPut("/api/admin/cards/team", (CardUpdateTeamRequest req, GameStateManager game) =>
{
    bool ok = game.UpdateCardTeam(req.Id, req.Team);
    return ok
        ? Results.Ok(new { success = true, version = game.CardsVersion })
        : Results.BadRequest(new { success = false });
});

// ══════════════════════════════════════════════
//  CLEAR DB API
// ══════════════════════════════════════════════

// POST /api/admin/clear — clear data
app.MapPost("/api/admin/clear", (ClearRequest req, GameStateManager game) =>
{
    switch (req.What)
    {
        case "games": game.ClearGames(); break;
        case "cards": game.ClearCards(); break;
        case "players": game.ClearPlayers(); break;
        case "all": game.ClearAll(); break;
        default: return Results.BadRequest(new { success = false, error = "what non valido." });
    }
    return Results.Ok(new { success = true });
});

// ══════════════════════════════════════════════
//  PUSH / FETCH CARDS API
// ══════════════════════════════════════════════

// POST /api/admin/cards/push — push current cards to all phones
app.MapPost("/api/admin/cards/push", (GameStateManager game) =>
{
    game.PushCardsToAllPhones();
    return Results.Ok(new { success = true, pushed_to = game.GetPlayers().Count });
});

// POST /api/admin/cards/fetch — request cards from all phones
app.MapPost("/api/admin/cards/fetch", (GameStateManager game) =>
{
    game.RequestCardsFromAllPhones();
    return Results.Ok(new { success = true });
});

// POST /api/admin/cards/push/{playerId} — push to one phone
app.MapPost("/api/admin/cards/push/{playerId}", (int playerId, GameStateManager game) =>
{
    game.PushCardsToPhone(playerId);
    return Results.Ok(new { success = true });
});

// POST /api/admin/cards/fetch/{playerId} — request from one phone
app.MapPost("/api/admin/cards/fetch/{playerId}", (int playerId, GameStateManager game) =>
{
    game.RequestCardsFromPhone(playerId);
    return Results.Ok(new { success = true });
});

// POST /api/cards/ack — client acknowledges receipt of pushed cards
app.MapPost("/api/cards/ack", (CardAckRequest req, GameStateManager game) =>
{
    game.AcknowledgeCardPush(req.PlayerId, req.Version);
    return Results.Ok(new { success = true });
});

app.MapGet("/", () => Results.Redirect("/admin"));

// URL senza estensione della pagina di controllo Dominio (comodo da raggiungere)
app.MapGet("/admin/dominio", () => Results.Redirect("/admin/dominio.html"));

// Lightweight schema migration for the GameResults table.
// EnsureCreated() does not alter an existing DB file, so any column added
// after the DB was first created must be added here (SQLite ALTER TABLE ADD COLUMN).
static void EnsureGameResultsSchema(AppDbContext db)
{
    var columns = new System.Collections.Generic.HashSet<string>();
    using (var cmd = db.Database.GetDbConnection().CreateCommand())
    {
        cmd.CommandText = "PRAGMA table_info(GameResults)";
        var conn = cmd.Connection;
        if (conn != null && conn.State != System.Data.ConnectionState.Open)
            conn.Open();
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
