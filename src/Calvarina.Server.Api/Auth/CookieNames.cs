namespace Calvarina.Server.Api.Auth;

public static class CookieNames
{
    /// <summary>Sessione admin (la "bolla" dashboard + impostazioni).</summary>
    public const string AdminSession = "calv_admin";
    /// <summary>Biglietto per la pagina game della partita in corso.</summary>
    public const string GameTicket = "calv_game";
    /// <summary>Browser autorizzato in modo permanente come console di gioco.</summary>
    public const string ConsoleBrowser = "calv_console";
}
