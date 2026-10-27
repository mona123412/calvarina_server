namespace Calvarina.Contracts.Realtime.Messages;

/// <summary>Richiesta di sincronizzazione orologio (stile NTP). T0 = ora locale del client all'invio.</summary>
public class TimePingMessage
{
    public double T0 { get; set; }
}
