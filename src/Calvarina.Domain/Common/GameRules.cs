namespace Calvarina.Domain.Common;

/// <summary>Limiti e costanti di gioco in un unico posto.</summary>
public static class GameRules
{
    public const int MinTeams = 2;
    public const int MaxDeviceNameLength = 24;
    public const int MaxTeamNameLength = 24;
    public const int MinCountdownSeconds = 3;
    public const int MaxCountdownSeconds = 30;
    public const int MaxDurationMinutes = 600;

    /// <summary>In lobby, un telefono scollegato da più di questo tempo viene rimosso.</summary>
    public static readonly TimeSpan StaleDeviceTimeout = TimeSpan.FromMinutes(3);
}
