using Calvarina.Data.Stores;
using Calvarina.Server.Api.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Calvarina.Server.Api.Endpoints;

/// <summary>Storico partite e statistiche dal database.</summary>
public static class AdminHistoryEndpoints
{
    public static void MapAdminHistoryEndpoints(this RouteGroupBuilder admin)
    {
        admin.MapGet("/history", async (GameHistoryStore store, int? take) =>
            Results.Ok(await store.ListAsync(Math.Clamp(take ?? 100, 1, 1000))));

        admin.MapGet("/history/{id:int}", async (int id, GameHistoryStore store) =>
            await store.GetResultAsync(id) is { } result ? Results.Ok(result) : ApiResults.Fail("Partita non trovata.", 404));

        admin.MapDelete("/history/{id:int}", async (int id, GameHistoryStore store) =>
            await store.DeleteAsync(id) ? ApiResults.Ok("Partita eliminata dallo storico.") : ApiResults.Fail("Partita non trovata.", 404));

        admin.MapGet("/stats", async (StatisticsQuery stats) => Results.Ok(await stats.ComputeAsync()));
    }
}
