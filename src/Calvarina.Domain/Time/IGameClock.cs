namespace Calvarina.Domain.Time;

/// <summary>
/// Orologio monotono del server in millisecondi. Non salta mai avanti/indietro
/// (a differenza dell'ora di sistema), quindi è la base di tutti i tempi di gioco.
/// </summary>
public interface IGameClock
{
    double NowMs { get; }
}
