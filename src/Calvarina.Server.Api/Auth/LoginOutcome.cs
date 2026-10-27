namespace Calvarina.Server.Api.Auth;

public sealed record LoginOutcome(bool Ok, string Message, TimeSpan? RetryAfter = null)
{
    public static readonly LoginOutcome Success = new(true, "");
    public static readonly LoginOutcome Wrong = new(false, "Password errata.");

    public static LoginOutcome Throttled(TimeSpan wait) =>
        new(false, $"Troppi tentativi: riprova tra {Math.Ceiling(wait.TotalSeconds)} secondi.", wait);
}
