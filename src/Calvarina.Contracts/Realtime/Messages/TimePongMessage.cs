namespace Calvarina.Contracts.Realtime.Messages;

/// <summary>
/// Risposta di sincronizzazione: T1 = ricezione sul server, T2 = invio dal server.
/// Il client registra T3 alla ricezione e calcola offset = ((T1-T0)+(T2-T3))/2.
/// </summary>
public class TimePongMessage
{
    public double T0 { get; set; }
    public double T1 { get; set; }
    public double T2 { get; set; }
}
