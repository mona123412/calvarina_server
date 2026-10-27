using Calvarina.Security.Passwords;
using Calvarina.Server.Api.Auth;
using Calvarina.Server.Api.Http;
using Calvarina.Server.Api.Http.Requests;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Calvarina.Server.Api.Endpoints;

/// <summary>Cambio, eliminazione e richiesta della password admin (sempre con la password attuale).</summary>
public static class AdminPasswordEndpoints
{
    public static void MapAdminPasswordEndpoints(this RouteGroupBuilder admin)
    {
        admin.MapPost("/password/change", async (HttpContext ctx, PasswordChangeRequest req, AdminAuthService auth) =>
        {
            if (!auth.CheckCurrent(ctx, req.CurrentPassword, out var error)) return ApiResults.Fail(error);
            if (PasswordPolicy.Validate(req.NewPassword) is { } invalid) return ApiResults.Fail(invalid);
            await auth.ChangePasswordAsync(ctx, req.NewPassword!);
            return ApiResults.Ok("Password aggiornata.");
        });

        admin.MapPost("/password/delete", async (HttpContext ctx, PasswordConfirmRequest req, AdminAuthService auth) =>
        {
            if (!auth.HasPassword) return ApiResults.Fail("Non c'è nessuna password da eliminare.");
            if (!auth.CheckCurrent(ctx, req.CurrentPassword, out var error)) return ApiResults.Fail(error);
            await auth.DeletePasswordAsync();
            return ApiResults.Ok("Password eliminata: dashboard e impostazioni sono ora libere.");
        });

        admin.MapPost("/password/require", async (HttpContext ctx, PasswordRequirementRequest req, AdminAuthService auth) =>
        {
            if (!auth.HasPassword) return ApiResults.Fail("Imposta prima una password.");
            if (!auth.CheckCurrent(ctx, req.CurrentPassword, out var error)) return ApiResults.Fail(error);
            await auth.SetRequirePasswordAsync(req.RequirePassword);
            return ApiResults.Ok(req.RequirePassword ? "La password verrà richiesta." : "La password non verrà più richiesta.");
        });
    }
}
