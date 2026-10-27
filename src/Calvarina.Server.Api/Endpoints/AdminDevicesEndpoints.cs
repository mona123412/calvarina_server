using Calvarina.Domain.Engine;
using Calvarina.Server.Api.Http;
using Calvarina.Server.Api.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Calvarina.Server.Api.Endpoints;

public static class AdminDevicesEndpoints
{
    public static void MapAdminDevicesEndpoints(this RouteGroupBuilder admin)
    {
        admin.MapPost("/devices/{id:int}/kick", (int id, GameEngine e) => ApiResults.From(e.Kick(id)));

        // Preleva le carte lette e salvate nelle impostazioni del telefono scelto e le aggiunge a quelle accettate.
        admin.MapPost("/devices/{id:int}/fetch-cards", async (int id, CardDistributionService distribution, ConfigurationService config) =>
        {
            var cards = await distribution.RequestFromDeviceAsync(id, TimeSpan.FromSeconds(10));
            if (cards == null) return ApiResults.Fail("Il telefono non ha risposto (è collegato?).");
            int added = await config.ImportCardsAsync(cards);
            return Results.Ok(new
            {
                ok = true,
                message = $"Ricevute {cards.Count} carte dal telefono, {added} nuove aggiunte.",
                cards,
                added
            });
        });
    }
}
