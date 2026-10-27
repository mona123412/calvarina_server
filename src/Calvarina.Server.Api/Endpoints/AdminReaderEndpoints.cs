using Calvarina.NfcReader;
using Calvarina.Server.Api.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Calvarina.Server.Api.Endpoints;

/// <summary>Lettore NFC collegato al dispositivo server.</summary>
public static class AdminReaderEndpoints
{
    public static void MapAdminReaderEndpoints(this RouteGroupBuilder admin)
    {
        admin.MapGet("/reader", (INfcReaderService reader) =>
            Results.Ok(new { available = reader.IsAvailable, name = reader.ReaderName }));

        admin.MapPost("/reader/read", async (INfcReaderService reader, HttpContext ctx) =>
        {
            if (!reader.IsAvailable) return ApiResults.Fail("Nessun lettore NFC collegato al server.");
            var uid = await reader.WaitForCardAsync(TimeSpan.FromSeconds(15), ctx.RequestAborted);
            return uid == null
                ? ApiResults.Fail("Nessuna carta letta: riprova.")
                : Results.Ok(new { ok = true, uid });
        });
    }
}
