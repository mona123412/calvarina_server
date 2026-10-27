using Calvarina.Contracts.Enums;

namespace Calvarina.Contracts.Realtime.Messages;

public class HelloMessage
{
    public ClientRole Role { get; set; }
    /// <summary>Pagine web: nome della pagina (lobby, dashboard, game), solo informativo.</summary>
    public string? Page { get; set; }
}
