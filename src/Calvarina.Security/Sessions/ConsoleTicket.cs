namespace Calvarina.Security.Sessions;

/// <summary>Biglietto della pagina game: partita per cui vale e pagina di provenienza.</summary>
public sealed record ConsoleTicket(int GameId, string Origin);
