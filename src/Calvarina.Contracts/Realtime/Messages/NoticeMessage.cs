using Calvarina.Contracts.Enums;

namespace Calvarina.Contracts.Realtime.Messages;

public class NoticeMessage
{
    public NoticeLevel Level { get; set; }
    public string Text { get; set; } = "";
}
