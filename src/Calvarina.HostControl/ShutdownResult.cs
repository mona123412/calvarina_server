namespace Calvarina.HostControl;

public sealed record ShutdownResult(bool Ok, string Message)
{
    public static ShutdownResult Success(string message) => new(true, message);
    public static ShutdownResult Fail(string message) => new(false, message);
}
