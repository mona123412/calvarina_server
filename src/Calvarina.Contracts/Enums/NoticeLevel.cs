using System.Text.Json.Serialization;

namespace Calvarina.Contracts.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<NoticeLevel>))]
public enum NoticeLevel
{
    Info,
    Success,
    Warning,
    Error
}
