using Calvarina.Data.Stores;
using Calvarina.Server.Api.Auth;
using Calvarina.Server.Api.Http;
using Calvarina.Server.Api.Http.Requests;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Calvarina.Server.Api.Endpoints;

/// <summary>Autorizzazione permanente di un browser (es. tablet) come console della pagina game.</summary>
public static class AdminConsoleEndpoints
{
    public static void MapAdminConsoleEndpoints(this RouteGroupBuilder admin)
    {
        admin.MapGet("/console", async (HttpContext ctx, ConsoleAccessService access, ConsoleBrowserStore store) =>
            Results.Ok(new
            {
                authorizedBrowsers = await store.CountAsync(),
                thisBrowserAuthorized = await access.IsAuthorizedBrowserAsync(ctx),
                isServerDevice = ClientAddress.IsLocal(ctx)
            }));

        admin.MapPost("/console/authorize", async (HttpContext ctx, ConsoleAuthorizeRequest req, ConsoleAccessService access) =>
        {
            await access.AuthorizeBrowserAsync(ctx, req.Label ?? "");
            return ApiResults.Ok("Questo browser è ora autorizzato come console di gioco.");
        });

        admin.MapPost("/console/revoke-all", async (ConsoleBrowserStore store) =>
        {
            await store.ClearAsync();
            return ApiResults.Ok("Autorizzazioni dei browser console revocate.");
        });
    }
}
