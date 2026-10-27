namespace Calvarina.Contracts.State;

/// <summary>
/// Tempi espressi nell'orologio del server (ms monotoni). Ogni client converte con il proprio
/// offset sincronizzato, così tutti scattano nello stesso istante a prescindere dal lag.
/// </summary>
public class TimingDto
{
    /// <summary>Countdown: istante esatto di inizio (o ripresa) della partita.</summary>
    public double? StartAtMs { get; set; }
    /// <summary>In gioco: istante previsto di fine per tempo scaduto (null se il tempo è sospeso).</summary>
    public double? EndAtMs { get; set; }
    /// <summary>Millisecondi di gioco rimanenti quando il timer non sta scorrendo.</summary>
    public double RemainingMs { get; set; }
    public double DurationMs { get; set; }
    public bool Running { get; set; }
}
