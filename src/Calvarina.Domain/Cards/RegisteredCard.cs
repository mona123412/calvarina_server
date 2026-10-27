namespace Calvarina.Domain.Cards;

/// <summary>Carta NFC accettata dal server (Uid già normalizzato).</summary>
public sealed record RegisteredCard(string Uid, string Label, int? TeamId);
