using System.Text.Json;

namespace Calvarina.Contracts.Realtime;

/// <summary>Opzioni JSON condivise: server, telefoni e pagine web parlano tutti camelCase.</summary>
public static class RealtimeJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static string Serialize(string type, object? data) =>
        JsonSerializer.Serialize(new { type, data }, Options);

    public static RealtimeEnvelope? Parse(string json)
    {
        try { return JsonSerializer.Deserialize<RealtimeEnvelope>(json, Options); }
        catch (JsonException) { return null; }
    }

    public static T? Read<T>(RealtimeEnvelope envelope)
    {
        if (envelope.Data is not { } data || data.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            return default;
        try { return data.Deserialize<T>(Options); }
        catch (JsonException) { return default; }
    }
}
