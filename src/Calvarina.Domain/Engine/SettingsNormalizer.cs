using System.Text.Json;
using Calvarina.Contracts.Enums;
using Calvarina.Contracts.Realtime;
using Calvarina.Contracts.Settings;
using Calvarina.Domain.Common;

namespace Calvarina.Domain.Engine;

/// <summary>
/// Rende coerenti le impostazioni: limita i valori e spegne le opzioni che non hanno senso
/// insieme (es. dinamica senza NFC, reset bandiere senza stop).
/// </summary>
public static class SettingsNormalizer
{
    public static GameSettingsDto Normalize(GameSettingsDto input)
    {
        var s = Clone(input);
        s.DurationMinutes = Math.Clamp(s.DurationMinutes, 1, GameRules.MaxDurationMinutes);
        s.CountdownSeconds = Math.Clamp(s.CountdownSeconds, GameRules.MinCountdownSeconds, GameRules.MaxCountdownSeconds);

        s.Deathmatch ??= new();
        s.Deathmatch.DeathsVisibility ??= new();

        var f = s.CaptureFlag ??= new();
        if (!f.UseNfc && f.FlagType == FlagType.Dynamic) f.FlagType = FlagType.Static;
        if (f.FlagType != FlagType.Scattered) { f.StopOnCapture = false; f.ResetFlagsOnStop = false; }
        if (!f.StopOnCapture) f.ResetFlagsOnStop = false;
        if (f.FlagType == FlagType.Dynamic) f.EndWhenAllCaptured = false;
        if (f.FlagType == FlagType.Scattered && f.StopOnCapture) f.EndWhenAllCaptured = false;
        f.CodeDigits = Math.Clamp(f.CodeDigits, 3, 4);
        f.FlagsVisibility ??= new();

        var d = s.Domination ??= new();
        d.ExponentStepSeconds = Math.Clamp(d.ExponentStepSeconds, 1, 3600);
        d.DecaySeconds = Math.Clamp(d.DecaySeconds, 5, 3600);
        d.DecayTimerVisibility ??= new();
        d.PointsVisibility ??= new();

        var b = s.Bomb ??= new();
        b.FuseSeconds = Math.Clamp(b.FuseSeconds, 5, 3600);
        b.Arm = NormalizeChallenge(b.Arm, allowNone: true);
        b.Defuse = NormalizeChallenge(b.Defuse, allowNone: false);
        b.TimerVisibility ??= new();

        s.PageAccess ??= new();
        return s;
    }

    /// <summary>Il disinnesco richiede sempre una prova; l'innesco può anche non averla.</summary>
    private static BombChallengeDto NormalizeChallenge(BombChallengeDto? c, bool allowNone)
    {
        c ??= new BombChallengeDto { Method = allowNone ? BombChallengeMethod.None : BombChallengeMethod.HoldButton };
        if (!allowNone && c.Method == BombChallengeMethod.None) c.Method = BombChallengeMethod.HoldButton;
        c.HoldSeconds = Math.Clamp(c.HoldSeconds, 1, 120);
        c.Level = Math.Clamp(c.Level, 1, 20);
        c.CustomHtml ??= "";
        c.CustomScript ??= "";
        return c;
    }

    public static GameSettingsDto Clone(GameSettingsDto s) =>
        JsonSerializer.Deserialize<GameSettingsDto>(JsonSerializer.Serialize(s, RealtimeJson.Options), RealtimeJson.Options)!;

    /// <summary>Copia pubblica: senza il codice dei minigiochi personalizzati (serve solo alla pagina game).</summary>
    public static GameSettingsDto ToPublic(GameSettingsDto s)
    {
        var copy = Clone(s);
        foreach (var challenge in new[] { copy.Bomb.Arm, copy.Bomb.Defuse })
        {
            challenge.CustomHtml = "";
            challenge.CustomScript = "";
        }
        return copy;
    }
}
