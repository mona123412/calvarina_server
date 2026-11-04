using Calvarina.Contracts.State;

namespace Calvarina.Domain.Modes.CaptureFlag;

/// <summary>Una bandiera in gioco: una carta NFC registrata oppure un codice generato.</summary>
public sealed class Flag
{
    /// <summary>Identificativo pubblico (UID carta o "B1", "B2"...).</summary>
    public required string Id { get; init; }
    public required string Label { get; init; }
    /// <summary>UID della carta (solo con NFC).</summary>
    public string? CardUid { get; init; }
    /// <summary>Codice segreto (solo senza NFC). Cambia quando le bandiere tornano in gioco.</summary>
    public string? Code { get; set; }
    /// <summary>Statica senza NFC: telefono che mostra il codice di questa bandiera.</summary>
    public int? HolderDeviceId { get; init; }
    /// <summary>Sparsa senza NFC: pagina game che mostra il codice di questa bandiera.</summary>
    public string? ConsolePageKey { get; init; }
    public int? OriginalTeamId { get; init; }
    public int? OwnerTeamId { get; set; }
    /// <summary>Non più catturabile.</summary>
    public bool Locked { get; set; }

    public SecretCodeDto ToSecret() => new()
    {
        FlagId = Id,
        Label = Label,
        Code = Code ?? "",
        Captured = Locked,
        CapturedByTeamId = Locked ? OwnerTeamId : null
    };
}
