using Calvarina.Domain.Engine;
using Calvarina.NfcReader;
using Calvarina.Server.Api.Auth;
using Calvarina.Server.Api.Http;
using Calvarina.Server.Api.Http.Requests;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Calvarina.Server.Api.Endpoints;

/// <summary>Pagina game: richiesta del biglietto e azioni di gioco (bandiere, dominio, bomba, emergenza).</summary>
public static class ConsoleEndpoints
{
    private const string Console = "la console di gioco";

    public static void MapConsoleEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/console/claim", async (HttpContext ctx, ConsoleClaimRequest req, ConsoleAccessService access) =>
            ApiResults.From(await access.ClaimAsync(ctx, req.Origin)));

        var console = app.MapGroup("/api/console").AddEndpointFilter<ConsoleTicketFilter>();

        console.MapGet("/state", (HttpContext ctx, GameEngine engine, ConsoleAccessService access, INfcReaderService reader) =>
            Results.Ok(new
            {
                gameId = engine.GameId,
                origin = access.GetTicket(ctx)!.Origin,
                settings = engine.GetActiveSettings(),
                readerAvailable = reader.IsAvailable
            }));

        // Sparsa senza NFC: ogni pagina aperta (identificata da una chiave generata dalla pagina)
        // mostra il codice di una propria bandiera.
        console.MapGet("/flag", (string? page, GameEngine e) => Results.Ok(new { flag = e.GetConsoleFlag(page) }));
        console.MapPost("/domination", (DominationClaimRequest req, GameEngine e) => ApiResults.From(e.ClaimDomination(req.TeamId)));

        console.MapPost("/bomb/arm", (BombArmRequest req, GameEngine e) =>
        {
            var result = e.ArmBombFromConsole(null, req.Code);
            return result.Outcome == Contracts.Enums.ScanOutcome.Accepted
                ? ApiResults.Ok(result.Message)
                : ApiResults.Fail(result.Message);
        });

        console.MapPost("/bomb/hold-start", (GameEngine e) => ApiResults.From(e.StartBombHold()));
        console.MapPost("/bomb/hold-stop", (GameEngine e) => ApiResults.From(e.StopBombHold()));
        console.MapPost("/bomb/minigame-complete", (GameEngine e) => ApiResults.From(e.CompleteMinigame()));
        console.MapPost("/cancel-countdown", (GameEngine e) => ApiResults.From(e.CancelCountdown(Console)));
        console.MapPost("/emergency", (GameEngine e) => ApiResults.From(e.EmergencyStop(Console)));
    }
}
