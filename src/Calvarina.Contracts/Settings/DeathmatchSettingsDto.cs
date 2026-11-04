namespace Calvarina.Contracts.Settings;

public class DeathmatchSettingsDto
{
    /// <summary>Chi vede le morti sui telefoni (le proprie si vedono sempre).</summary>
    public TeamVisibilityDto DeathsVisibility { get; set; } = new();
}
