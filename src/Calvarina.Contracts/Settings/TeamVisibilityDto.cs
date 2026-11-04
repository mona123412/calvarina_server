namespace Calvarina.Contracts.Settings;

/// <summary>Chi vede un dato sui telefoni durante la partita.</summary>
public class TeamVisibilityDto
{
    /// <summary>I giocatori vedono il dato della propria squadra.</summary>
    public bool Own { get; set; } = true;
    /// <summary>I giocatori vedono il dato delle squadre avversarie.</summary>
    public bool Enemies { get; set; } = true;

    public bool IsVisible(bool ownTeam) => ownTeam ? Own : Enemies;
}
