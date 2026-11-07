using Calvarina.Contracts.Enums;
using Calvarina.Contracts.Realtime;
using Calvarina.Contracts.Realtime.Messages;
using Calvarina.Domain.Engine;
using Calvarina.HostControl;
using Calvarina.Realtime;
using Calvarina.Server.Api.Auth;
using Calvarina.Server.Api.Http;
using Calvarina.Server.Api.Http.Requests;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Calvarina.Server.Api.Endpoints;

/// <summary>Dispositivo del server: spegnimento del Raspberry Pi (con la password attuale).</summary>
public static class AdminSystemEndpoints
{
    private static readonly TimeSpan ShutdownDelay = TimeSpan.FromSeconds(3);

    public static void MapAdminSystemEndpoints(this RouteGroupBuilder admin)
    {
        admin.MapGet("/system", (IHostPowerService power) =>
        {
            var info = power.GetInfo();
            return Results.Ok(new { canShutdown = info.CanShutdown, deviceModel = info.DeviceModel });
        });

        admin.MapPost("/system/shutdown", async (HttpContext ctx, PasswordConfirmRequest req, AdminAuthService auth,
            IHostPowerService power, GameEngine engine, RealtimeBroadcaster broadcaster) =>
        {
            if (!power.GetInfo().CanShutdown)
                return ApiResults.Fail("Lo spegnimento è disponibile solo quando il server gira su un Raspberry Pi.");
            if (engine.Phase is GamePhase.PreGame or GamePhase.Countdown or GamePhase.InGame)
                return ApiResults.Fail("Partita in corso: terminala prima di spegnere il server.");
            if (!auth.CheckCurrent(ctx, req.CurrentPassword, out var error)) return ApiResults.Fail(error);

            var result = await power.ShutdownAsync(ShutdownDelay);
            if (!result.Ok) return ApiResults.Fail(result.Message);
            broadcaster.ToAll(MessageTypes.Notice, new NoticeMessage { Level = NoticeLevel.Warning, Text = "Il server si sta spegnendo." });
            return ApiResults.Ok(result.Message);
        });
    }
}
