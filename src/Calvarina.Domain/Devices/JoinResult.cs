namespace Calvarina.Domain.Devices;

public sealed record JoinResult(bool Ok, string Error, Device? Device)
{
    public static JoinResult Fail(string error) => new(false, error, null);
    public static JoinResult Success(Device device) => new(true, "", device);
}
