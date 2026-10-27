namespace Calvarina.Server.Api.Http;

/// <summary>Risposta standard delle azioni: esito e messaggio da mostrare.</summary>
public sealed record ApiMessage(bool Ok, string Message);
