using Calvarina.Contracts.Enums;

namespace Calvarina.Contracts.Settings;

public class DominationSettingsDto
{
    public DominationScoring Scoring { get; set; } = DominationScoring.Linear;
    /// <summary>Esponenziale: ogni quanti secondi di possesso continuo la x aumenta di 1.</summary>
    public int ExponentStepSeconds { get; set; } = 30;
}
