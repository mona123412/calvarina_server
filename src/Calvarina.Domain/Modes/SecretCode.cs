namespace Calvarina.Domain.Modes;

/// <summary>Codice segreto di una bandiera (TeamId = squadra proprietaria, null = neutra).</summary>
public sealed record SecretCode(string Label, string Code, int? TeamId, bool Captured);
