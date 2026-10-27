namespace Calvarina.Data.Entities;

public class CardEntity
{
    public string Uid { get; set; } = "";
    public string Label { get; set; } = "";
    public int? TeamId { get; set; }
    public DateTime AddedAtUtc { get; set; }
}
