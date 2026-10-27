using Calvarina.Contracts.Lobby;
using Calvarina.Domain.Engine;
using Calvarina.Server.Api.Http;
using Calvarina.Server.Api.Http.Requests;
using Calvarina.Server.Api.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Calvarina.Server.Api.Endpoints;

public static class AdminCardsEndpoints
{
    public static void MapAdminCardsEndpoints(this RouteGroupBuilder admin)
    {
        admin.MapGet("/cards", (GameEngine e) =>
        {
            var (version, cards) = e.GetCards();
            return Results.Ok(new
            {
                version,
                cards = cards.Select(c => new CardDto { Uid = c.Uid, Label = c.Label, TeamId = c.TeamId })
            });
        });

        admin.MapPost("/cards", async (CardRequest req, ConfigurationService config) =>
            ApiResults.From(await config.UpsertCardAsync(req.Uid, req.Label, req.TeamId)));

        admin.MapDelete("/cards/{uid}", async (string uid, ConfigurationService config) =>
            ApiResults.From(await config.DeleteCardAsync(uid)));

        admin.MapPost("/cards/clear", async (ConfigurationService config) =>
            ApiResults.From(await config.ClearCardsAsync()));

        admin.MapPost("/cards/push", (CardDistributionService distribution) =>
        {
            int count = distribution.PushToAll();
            return ApiResults.Ok($"Carte inviate a {count} telefoni.");
        });
    }
}
