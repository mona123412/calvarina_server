namespace Calvarina.Contracts.State;

public class FlagStatusDto
{
    /// <summary>Identificativo pubblico della bandiera (UID carta, oppure "B1", "B2"... per i codici).</summary>
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    /// <summary>Squadra che possiede la bandiera ora (null = neutra/non presa).</summary>
    public int? OwnerTeamId { get; set; }
    /// <summary>Squadra a cui apparteneva all'inizio (statica/dinamica).</summary>
    public int? OriginalTeamId { get; set; }
    /// <summary>Non più catturabile (statica già rubata, sparsa già presa).</summary>
    public bool Locked { get; set; }
}
