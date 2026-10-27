using Calvarina.Contracts.Lobby;
using Calvarina.Domain.Engine;
using Calvarina.Server.Api.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Calvarina.Server.Api.Endpoints;

/// <summary>Endpoint aperti a tutti (telefoni prima di entrare, pagina lobby).</summary>
public static class PublicEndpoints
{
    public static void MapPublicEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/lobby", (GameEngine engine, CalvarinaServerOptions options) =>
            new LobbyInfoDto { ServerName = options.ServerName, Snapshot = engine.GetSnapshot() });

        app.MapGet("/api/health", () => Results.Ok(new { ok = true }));
    }
}
