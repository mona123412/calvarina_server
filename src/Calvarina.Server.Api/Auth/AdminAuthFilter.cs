using Calvarina.Server.Api.Http;
using Microsoft.AspNetCore.Http;

namespace Calvarina.Server.Api.Auth;

/// <summary>Protegge tutti gli endpoint /api/admin: senza sessione valida risponde 401.</summary>
public sealed class AdminAuthFilter : IEndpointFilter
{
    private readonly AdminAuthService _auth;

    public AdminAuthFilter(AdminAuthService auth) => _auth = auth;

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        if (!_auth.IsAuthorized(context.HttpContext))
            return ApiResults.Fail("Accesso riservato: inserisci la password.", StatusCodes.Status401Unauthorized);
        return await next(context);
    }
}
