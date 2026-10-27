using Calvarina.Server.Api.Auth;
using Calvarina.Server.Api.Http;
using Calvarina.Server.Api.Http.Requests;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Calvarina.Server.Api.Endpoints;

/// <summary>Ingresso e uscita dalla "bolla" admin.</summary>
public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth");

        group.MapGet("/status", (HttpContext ctx, AdminAuthService auth) => Results.Ok(new
        {
            hasPassword = auth.HasPassword,
            requirePassword = auth.RequirePassword,
            authorized = auth.IsAuthorized(ctx)
        }));

        group.MapPost("/login", (HttpContext ctx, LoginRequest req, AdminAuthService auth) =>
        {
            var outcome = auth.Login(ctx, req.Password);
            if (outcome.Ok) return ApiResults.Ok();
            return ApiResults.Fail(outcome.Message,
                outcome.RetryAfter.HasValue ? StatusCodes.Status429TooManyRequests : StatusCodes.Status401Unauthorized);
        });

        group.MapPost("/logout", (HttpContext ctx, AdminAuthService auth) =>
        {
            auth.Logout(ctx);
            return ApiResults.Ok();
        });
    }
}
