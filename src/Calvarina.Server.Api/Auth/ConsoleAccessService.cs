using Calvarina.Contracts.Enums;
using Calvarina.Data.Stores;
using Calvarina.Domain.Common;
using Calvarina.Domain.Engine;
using Calvarina.Security.Sessions;
using Calvarina.Security.Tokens;
using Calvarina.Server.Api.Http;
using Microsoft.AspNetCore.Http;

namespace Calvarina.Server.Api.Auth;

/// <summary>
/// Chi può aprire la pagina game. Serve un biglietto valido solo per la partita in corso, emesso a:
///  - dashboard: solo con sessione admin valida;
///  - lobby: solo dal dispositivo del server stesso oppure da un browser autorizzato dall'admin.
/// Così un giocatore che digita l'indirizzo della pagina (o apre la lobby dal suo telefono)
/// non può, per esempio, assegnare il dominio a chi vuole.
/// </summary>
public sealed class ConsoleAccessService
{
    public const string FromLobby = "lobby";
    public const string FromDashboard = "dashboard";

    private readonly GameEngine _engine;
    private readonly AdminAuthService _auth;
    private readonly ConsoleTicketStore _tickets;
    private readonly ConsoleBrowserStore _browsers;

    public ConsoleAccessService(GameEngine engine, AdminAuthService auth, ConsoleTicketStore tickets, ConsoleBrowserStore browsers)
    {
        _engine = engine;
        _auth = auth;
        _tickets = tickets;
        _browsers = browsers;
    }

    public async Task<ActionResult> ClaimAsync(HttpContext context, string? origin)
    {
        if (_engine.Phase is GamePhase.Lobby or GamePhase.Results)
            return ActionResult.Fail("Nessuna partita in corso.");

        var access = _engine.GetActiveSettings().PageAccess;
        bool allowed = origin switch
        {
            FromDashboard => access.OpenFromDashboard && _auth.IsAuthorized(context),
            FromLobby => access.OpenFromLobby && (ClientAddress.IsLocal(context) || await IsAuthorizedBrowserAsync(context)),
            _ => false
        };
        if (!allowed) return ActionResult.Fail("Questo dispositivo non è autorizzato ad aprire la pagina di gioco.");

        CookieWriter.Set(context.Response, CookieNames.GameTicket, _tickets.Issue(_engine.GameId, origin!));
        return ActionResult.Success();
    }

    public ConsoleTicket? GetTicket(HttpContext context) =>
        _engine.Phase == GamePhase.Lobby
            ? null
            : _tickets.Validate(context.Request.Cookies[CookieNames.GameTicket], _engine.GameId);

    public async Task AuthorizeBrowserAsync(HttpContext context, string label)
    {
        var token = SecureTokens.Create();
        await _browsers.AddAsync(SecureTokens.Fingerprint(token), string.IsNullOrWhiteSpace(label) ? "Console" : label.Trim());
        CookieWriter.Set(context.Response, CookieNames.ConsoleBrowser, token, TimeSpan.FromDays(3650));
    }

    public async Task<bool> IsAuthorizedBrowserAsync(HttpContext context)
    {
        var token = context.Request.Cookies[CookieNames.ConsoleBrowser];
        return !string.IsNullOrEmpty(token) && await _browsers.ExistsAsync(SecureTokens.Fingerprint(token));
    }
}
