using Calvarina.Contracts.Enums;

namespace Calvarina.Contracts.Settings;

public class DominationSettingsDto
{
    public DominationScoring Scoring { get; set; } = DominationScoring.Linear;
    /// <summary>Esponenziale: ogni quanti secondi di possesso continuo la x aumenta di 1.</summary>
    public int ExponentStepSeconds { get; set; } = 30;
    /// <summary>Il punto torna libero se la squadra che lo tiene non lo riconferma entro <see cref="DecaySeconds"/>.</summary>
    public bool DecayEnabled { get; set; }
    /// <summary>Secondi dall'ultimo clic dopo cui il punto torna libero.</summary>
    public int DecaySeconds { get; set; } = 60;
    /// <summary>Mostra sulla pagina game il tempo che resta prima che il punto torni libero.</summary>
    public bool DecayTimerOnConsole { get; set; } = true;
    /// <summary>Chi vede sui telefoni il tempo prima che il punto torni libero.</summary>
    public TeamVisibilityDto DecayTimerVisibility { get; set; } = new();
    /// <summary>Chi vede i punti sui telefoni.</summary>
    public TeamVisibilityDto PointsVisibility { get; set; } = new();
}
