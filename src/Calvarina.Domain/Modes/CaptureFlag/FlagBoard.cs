using Calvarina.Contracts.Lobby;
using Calvarina.Contracts.Settings;
using Calvarina.Contracts.Enums;
using Calvarina.Domain.Cards;
using Calvarina.Domain.Common;
using Calvarina.Domain.Devices;
using Calvarina.Domain.Teams;

namespace Calvarina.Domain.Modes.CaptureFlag;

/// <summary>Tabellone delle bandiere: chi le possiede e quante catture ha fatto ogni squadra.</summary>
public sealed class FlagBoard
{
    private readonly List<Flag> _flags = new();
    private readonly Dictionary<int, int> _captures = new();
    private readonly int _codeDigits;
    private int _nextNumber = 1;

    public FlagBoard(int codeDigits = 4) => _codeDigits = codeDigits;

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

    public Flag? FindByConsole(string pageKey) => _flags.FirstOrDefault(f => f.ConsolePageKey == pageKey);

    public IEnumerable<Flag> ShownBy(int deviceId) => _flags.Where(f => f.HolderDeviceId == deviceId);

    /// <summary>Statica senza NFC: bandiera della squadra il cui codice compare su questo telefono.</summary>
    public Flag AddDeviceFlag(Device device) => AddCodeFlag(new Flag
    {
        Id = NextId(), Label = $"Bandiera {device.Name}", Code = NewCode(),
        HolderDeviceId = device.Id, OriginalTeamId = device.TeamId, OwnerTeamId = device.TeamId
    });

    /// <summary>Sparsa senza NFC: bandiera neutra il cui codice compare su una pagina game.</summary>
    public Flag AddConsoleFlag(string pageKey)
    {
        var id = NextId();
        return AddCodeFlag(new Flag { Id = id, Label = $"Bandiera {id[1..]}", Code = NewCode(), ConsolePageKey = pageKey });
    }

    public bool RemoveDeviceFlags(int deviceId) => _flags.RemoveAll(f => f.HolderDeviceId == deviceId) > 0;

    /// <summary>Rimette in gioco tutte le bandiere (tornano alla squadra d'origine o neutre).</summary>
    public void ResetCaptures()
    {
        foreach (var f in _flags)
        {
            f.Locked = false;
            f.OwnerTeamId = f.OriginalTeamId;
        }
    }

    /// <summary>Nuovi codici a tutte le bandiere a codice (quelli vecchi potrebbero essere stati memorizzati).</summary>
    public void RegenerateCodes()
    {
        var codeFlags = _flags.Where(f => f.Code != null).ToList();
        foreach (var f in codeFlags) f.Code = null;
        foreach (var f in codeFlags) f.Code = NewCode();
    }

    private Flag AddCodeFlag(Flag flag)
    {
        _flags.Add(flag);
        return flag;
    }

    private string NextId() => $"B{_nextNumber++}";

    private string NewCode()
    {
        string code;
        do code = RandomCodeGenerator.GenerateOne(_codeDigits);
        while (_flags.Any(f => f.Code == code));
        return code;
    }

    /// <summary>
    /// Costruisce le bandiere iniziali. Con NFC: le carte (di squadra o neutre per la sparsa).
    /// Senza NFC: nella statica una bandiera per telefono; nella sparsa nessuna, le crea ogni pagina game.
    /// </summary>
    public static FlagBoard Build(CaptureFlagSettingsDto settings, IReadOnlyList<Team> teams, IEnumerable<Device> devices, CardCatalog cards)
    {
        var board = new FlagBoard(settings.CodeDigits);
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

        if (!scattered)
            foreach (var device in devices.Where(d => d.Connected).OrderBy(d => d.TeamId).ThenBy(d => d.Id))
                board.AddDeviceFlag(device);
        return board;
    }
}
