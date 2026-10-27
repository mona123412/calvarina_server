using System.Text.Json.Serialization;

namespace Calvarina.Contracts.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<ClientRole>))]
public enum ClientRole
{
    /// <summary>Telefono con l'app Calvarina.</summary>
    Device,
    /// <summary>Pagina web del server (lobby, dashboard, game).</summary>
    Web
}
