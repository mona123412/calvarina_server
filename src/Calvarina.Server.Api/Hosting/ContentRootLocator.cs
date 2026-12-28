namespace Calvarina.Server.Api.Hosting;

/// <summary>
/// Trova la cartella con <c>wwwroot</c>, <c>appsettings.json</c> e <c>data</c>.
/// Di norma è quella da cui si avvia il server (così è anche con <c>dotnet run</c>). Se lì non c'è
/// <c>wwwroot</c> si usa la cartella dell'eseguibile: il server scaricato parte anche da un
/// collegamento, da un servizio o da un'altra cartella.
/// </summary>
public static class ContentRootLocator
{
    /// <summary>Cartella da usare, oppure null per lasciare la scelta ad ASP.NET Core.</summary>
    public static string? Find(string[] args)
    {
        // Una cartella indicata a mano ha sempre la precedenza.
        if (args.Any(a => a.TrimStart('-', '/').StartsWith("contentRoot", StringComparison.OrdinalIgnoreCase)))
            return null;
        if (HasWebRoot(Directory.GetCurrentDirectory())) return null;
        return HasWebRoot(AppContext.BaseDirectory) ? AppContext.BaseDirectory : null;
    }

    private static bool HasWebRoot(string folder) => Directory.Exists(Path.Combine(folder, "wwwroot"));
}
