using Calvarina.Contracts.Settings;
using Calvarina.Domain.Engine;
using Calvarina.Server.Api.Http;
using Calvarina.Server.Api.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Calvarina.Server.Api.Endpoints;

public static class AdminSettingsEndpoints
{
    public static void MapAdminSettingsEndpoints(this RouteGroupBuilder admin)
    {
        admin.MapGet("/settings", (GameEngine engine) => engine.GetSettings());

        admin.MapPut("/settings", async (GameSettingsDto settings, ConfigurationService config) =>
            ApiResults.From(await config.SaveSettingsAsync(settings)));
    }
}
