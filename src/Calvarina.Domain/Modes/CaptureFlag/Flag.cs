namespace Calvarina.Domain.Modes.CaptureFlag;

/// <summary>Una bandiera in gioco: una carta NFC registrata oppure un codice generato.</summary>
public sealed class Flag
{
    /// <summary>Identificativo pubblico (UID carta o "B1", "B2"...).</summary>
    public required string Id { get; init; }
    public required string Label { get; init; }
    /// <summary>UID della carta (solo con NFC).</summary>
    public string? CardUid { get; init; }
    /// <summary>Codice segreto (solo senza NFC).</summary>
    public string? Code { get; init; }
    public int? OriginalTeamId { get; init; }

    public int? OwnerTeamId { get; set; }
    /// <summary>Non più catturabile.</summary>
    public bool Locked { get; set; }
}
