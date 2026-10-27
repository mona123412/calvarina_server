using Calvarina.Server.Api.Http;
using Microsoft.AspNetCore.Http;

namespace Calvarina.Server.Api.Auth;

/// <summary>Protegge le azioni della pagina game: senza biglietto valido risponde 403.</summary>
public sealed class ConsoleTicketFilter : IEndpointFilter
{
    private readonly ConsoleAccessService _access;

    public ConsoleTicketFilter(ConsoleAccessService access) => _access = access;

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        if (_access.GetTicket(context.HttpContext) == null)
            return ApiResults.Fail("Accesso negato alla pagina di gioco.", StatusCodes.Status403Forbidden);
        return await next(context);
    }
}
