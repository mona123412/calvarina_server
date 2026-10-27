using System.Net;
using Microsoft.AspNetCore.Http;

namespace Calvarina.Server.Api.Http;

public static class ClientAddress
{
    public static string Of(HttpContext context) => context.Connection.RemoteIpAddress?.ToString() ?? "?";

    /// <summary>True se la richiesta arriva dal dispositivo stesso su cui gira il server.</summary>
    public static bool IsLocal(HttpContext context)
    {
        var remote = context.Connection.RemoteIpAddress;
        if (remote == null) return false;
        if (IPAddress.IsLoopback(remote)) return true;
        var local = context.Connection.LocalIpAddress;
        return local != null && remote.Equals(local);
    }
}
