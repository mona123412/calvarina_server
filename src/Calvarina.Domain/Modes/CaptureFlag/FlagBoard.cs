using Calvarina.Contracts.Lobby;
using Calvarina.Contracts.Settings;
using Calvarina.Contracts.Enums;
using Calvarina.Domain.Cards;
using Calvarina.Domain.Common;
using Calvarina.Domain.Engine;
using Calvarina.Domain.Teams;

namespace Calvarina.Domain.Modes.CaptureFlag;

/// <summary>Tabellone delle bandiere: chi le possiede e quante catture ha fatto ogni squadra.</summary>
public sealed class FlagBoard
{
    private readonly List<Flag> _flags = new();
    private readonly Dictionary<int, int> _captures = new();

    public IReadOnlyList<Flag> Flags => _flags;

    public int CapturesOf(int teamId) => _captures.GetValueOrDefault(teamId);
    public void AddCapture(int teamId) => _captures[teamId] = CapturesOf(teamId) + 1;
    public int OwnedBy(int teamId) => _flags.Count(f => f.OwnerTeamId == teamId);

    public Flag? FindByCard(string? uid)
    {
        var key = CardIds.Normalize(uid);
        return _flags.FirstOrDefault(f => f.CardUid == key);
    }

    public Flag? FindByCode(string? code)
    {
        var key = (code ?? "").Trim();
        return key.Length == 0 ? null : _flags.FirstOrDefault(f => f.Code == key);
    }

    /// <summary>Costruisce le bandiere in base alle impostazioni e scrive gli eventuali codici nei segreti.</summary>
    public static FlagBoard Build(CaptureFlagSettingsDto settings, IReadOnlyList<Team> teams, CardCatalog cards, GameSecrets secrets)
    {
        var board = new FlagBoard();
        bool scattered = settings.FlagType == FlagType.Scattered;

        if (settings.UseNfc)
        {
            var source = scattered
                ? cards.All.Where(c => c.TeamId == null)
                : cards.All.Where(c => c.TeamId is int t && teams.Any(x => x.Id == t));
            foreach (var card in source.OrderBy(c => c.Label))
            {
                board._flags.Add(new Flag
                {
                    Id = card.Uid,
                    Label = string.IsNullOrWhiteSpace(card.Label) ? card.Uid : card.Label,
                    CardUid = card.Uid,
                    OriginalTeamId = scattered ? null : card.TeamId,
                    OwnerTeamId = scattered ? null : card.TeamId
                });
            }
            return board;
        }

        if (scattered)
        {
            var codes = RandomCodeGenerator.Generate(settings.CodeFlagCount, settings.CodeDigits);
            for (int i = 0; i < codes.Count; i++)
            {
                var label = $"Bandiera {i + 1}";
                board._flags.Add(new Flag { Id = $"B{i + 1}", Label = label, Code = codes[i] });
                secrets.FlagCodes.Add(new SecretCode(label, codes[i], null));
            }
        }
        else
        {
            var codes = RandomCodeGenerator.Generate(teams.Count, settings.CodeDigits);
            for (int i = 0; i < teams.Count; i++)
            {
                var label = $"Bandiera {teams[i].Name}";
                board._flags.Add(new Flag
                {
                    Id = $"B{i + 1}", Label = label, Code = codes[i],
                    OriginalTeamId = teams[i].Id, OwnerTeamId = teams[i].Id
                });
                secrets.FlagCodes.Add(new SecretCode(label, codes[i], teams[i].Id));
            }
        }
        return board;
    }
}
