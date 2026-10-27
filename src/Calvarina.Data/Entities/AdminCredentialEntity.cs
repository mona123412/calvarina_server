namespace Calvarina.Data.Entities;

/// <summary>Unica riga (Id = 1) con l'hash della password admin.</summary>
public class AdminCredentialEntity
{
    public int Id { get; set; } = 1;
    /// <summary>Hash Argon2id della password (null = nessuna password impostata).</summary>
    public string? PasswordHash { get; set; }
    /// <summary>False = la password esiste ma non viene chiesta.</summary>
    public bool RequirePassword { get; set; } = true;
    public DateTime UpdatedAtUtc { get; set; }
}
