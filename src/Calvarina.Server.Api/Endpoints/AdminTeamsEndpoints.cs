using Calvarina.Server.Api.Http;
using Calvarina.Server.Api.Http.Requests;
using Calvarina.Server.Api.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Calvarina.Server.Api.Endpoints;

public static class AdminTeamsEndpoints
{
    public static void MapAdminTeamsEndpoints(this RouteGroupBuilder admin)
    {
        admin.MapPost("/teams", async (TeamRequest req, ConfigurationService config) =>
            ApiResults.From(await config.AddTeamAsync(req.Name, req.Color)));

        admin.MapPut("/teams/{id:int}", async (int id, TeamRequest req, ConfigurationService config) =>
            ApiResults.From(await config.UpdateTeamAsync(id, req.Name, req.Color)));

        admin.MapDelete("/teams/{id:int}", async (int id, ConfigurationService config) =>
            ApiResults.From(await config.DeleteTeamAsync(id)));
    }
}
