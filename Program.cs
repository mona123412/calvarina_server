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
