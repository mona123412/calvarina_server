namespace Calvarina.Server.Api.Http.Requests;

public sealed record PasswordRequirementRequest(string? CurrentPassword, bool RequirePassword);
