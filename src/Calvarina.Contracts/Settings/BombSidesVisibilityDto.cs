namespace Calvarina.Contracts.Settings;

/// <summary>Quale schieramento della bomba vede un dato sui telefoni.</summary>
public class BombSidesVisibilityDto
{
    public bool Attackers { get; set; } = true;
    public bool Defenders { get; set; } = true;

    public bool IsVisible(bool attacker) => attacker ? Attackers : Defenders;
}
