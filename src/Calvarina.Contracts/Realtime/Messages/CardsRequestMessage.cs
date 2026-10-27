namespace Calvarina.Contracts.Realtime.Messages;

/// <summary>Il server chiede al telefono le carte lette e salvate nelle sue impostazioni.</summary>
public class CardsRequestMessage
{
    public string RequestId { get; set; } = "";
}
