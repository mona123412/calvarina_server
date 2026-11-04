using Calvarina.Domain.Engine;
using Calvarina.Server.Api.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Calvarina.Server.Api.Endpoints;

public static class AdminGameEndpoints
{
    private const string Admin = "l'organizzatore";

    public static void MapAdminGameEndpoints(this RouteGroupBuilder admin)
    {
        admin.MapPost("/game/start", (GameEngine e) => ApiResults.From(e.Start()));
        admin.MapPost("/game/end", (GameEngine e) => ApiResults.From(e.EndByAdmin()));
        admin.MapPost("/game/emergency", (GameEngine e) => ApiResults.From(e.EmergencyStop(Admin)));
        admin.MapPost("/game/cancel-countdown", (GameEngine e) => ApiResults.From(e.CancelCountdown(Admin)));
        admin.MapPost("/game/lobby", (GameEngine e) => ApiResults.From(e.ReturnToLobby()));

        // Codici segreti (bandiere / innesco bomba) della partita, quando non si usano le carte NFC.
        admin.MapGet("/game/secrets", (GameEngine e) =>
        {
            var secrets = e.GetSecrets();
            return Results.Ok(new
            {
                flagCodes = secrets.FlagCodes.Select(c => new { c.Label, c.Code, c.TeamId, c.Captured }),
                bombArmCode = secrets.BombArmCode
            });
        });
    }
}
