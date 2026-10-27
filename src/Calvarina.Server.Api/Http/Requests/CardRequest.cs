namespace Calvarina.Server.Api.Http.Requests;

public sealed record CardRequest(string? Uid, string? Label, int? TeamId);
