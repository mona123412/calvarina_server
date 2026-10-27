namespace Calvarina.Server.Api.Hosting;

public sealed class CalvarinaServerOptions
{
    public string ServerName { get; set; } = "Calvarina";
    /// <summary>Percorso del file SQLite.</summary>
    public string DatabasePath { get; set; } = "data/calvarina.db";
}
