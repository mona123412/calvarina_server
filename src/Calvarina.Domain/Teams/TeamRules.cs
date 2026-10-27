using System.Text.RegularExpressions;
using Calvarina.Domain.Common;

namespace Calvarina.Domain.Teams;

/// <summary>Regole sulle squadre: nome e colore sempre diversi, colore esadecimale valido.</summary>
public static partial class TeamRules
{
    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex ColorRegex();

    public static ActionResult Validate(IEnumerable<Team> existing, int? editingId, string name, string color)
    {
        name = name.Trim();
        if (name.Length == 0) return ActionResult.Fail("Il nome della squadra è obbligatorio.");
        if (name.Length > GameRules.MaxTeamNameLength) return ActionResult.Fail("Nome squadra troppo lungo.");
        if (!ColorRegex().IsMatch(color)) return ActionResult.Fail("Colore non valido (formato #rrggbb).");

        foreach (var t in existing)
        {
            if (t.Id == editingId) continue;
            if (string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase))
                return ActionResult.Fail($"Esiste già una squadra chiamata \"{t.Name}\".");
            if (string.Equals(t.Color, color, StringComparison.OrdinalIgnoreCase))
                return ActionResult.Fail($"Il colore è già usato dalla squadra \"{t.Name}\".");
        }
        return ActionResult.Success();
    }
}
