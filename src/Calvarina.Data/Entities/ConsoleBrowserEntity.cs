namespace Calvarina.Data.Entities;

/// <summary>Browser autorizzato dall'admin ad aprire la pagina game dalla lobby.</summary>
public class ConsoleBrowserEntity
{
    public int Id { get; set; }
    /// <summary>SHA-256 del gettone salvato nel cookie del browser (il gettone in chiaro non viene mai salvato).</summary>
    public string TokenHash { get; set; } = "";
    public string Label { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
}
