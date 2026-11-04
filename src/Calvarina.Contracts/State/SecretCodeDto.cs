namespace Calvarina.Contracts.State;

/// <summary>Codice segreto mostrato a un solo telefono o a una sola pagina game.</summary>
public class SecretCodeDto
{
    public string FlagId { get; set; } = "";
    public string Label { get; set; } = "";
    public string Code { get; set; } = "";
    /// <summary>La bandiera è già stata presa (il codice non vale più).</summary>
    public bool Captured { get; set; }
    /// <summary>Squadra che l'ha presa.</summary>
    public int? CapturedByTeamId { get; set; }
}
