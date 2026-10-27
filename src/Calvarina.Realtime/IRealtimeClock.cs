namespace Calvarina.Realtime;

/// <summary>Orologio monotono del server in millisecondi (lo stesso usato dal motore di gioco).</summary>
public interface IRealtimeClock
{
    double NowMs { get; }
}
