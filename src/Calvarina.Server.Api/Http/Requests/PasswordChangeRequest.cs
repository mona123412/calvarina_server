namespace Calvarina.Server.Api.Http.Requests;

public sealed record PasswordChangeRequest(string? CurrentPassword, string? NewPassword);
