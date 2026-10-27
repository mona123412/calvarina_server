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

        var f = s.CaptureFlag;
        if (!f.UseNfc && f.FlagType == FlagType.Dynamic) f.FlagType = FlagType.Static;
        if (f.FlagType != FlagType.Scattered) { f.StopOnCapture = false; f.ResetFlagsOnStop = false; }
        if (!f.StopOnCapture) f.ResetFlagsOnStop = false;
        if (f.FlagType == FlagType.Dynamic) f.EndWhenAllCaptured = false;
        if (f.FlagType == FlagType.Scattered && f.StopOnCapture) f.EndWhenAllCaptured = false;
        f.CodeDigits = Math.Clamp(f.CodeDigits, 3, 4);
        f.CodeFlagCount = Math.Clamp(f.CodeFlagCount, 1, 50);

        s.Domination.ExponentStepSeconds = Math.Clamp(s.Domination.ExponentStepSeconds, 1, 3600);

        var b = s.Bomb;
        b.FuseSeconds = Math.Clamp(b.FuseSeconds, 5, 3600);
        b.HoldSeconds = Math.Clamp(b.HoldSeconds, 1, 120);
        b.MinigameLevel = Math.Clamp(b.MinigameLevel, 1, 20);
        b.CustomHtml ??= "";
        b.CustomScript ??= "";
        return s;
    }

    public static GameSettingsDto Clone(GameSettingsDto s) =>
        JsonSerializer.Deserialize<GameSettingsDto>(JsonSerializer.Serialize(s, RealtimeJson.Options), RealtimeJson.Options)!;

    /// <summary>Copia pubblica: senza il codice del minigioco personalizzato (serve solo alla pagina game).</summary>
    public static GameSettingsDto ToPublic(GameSettingsDto s)
    {
        var copy = Clone(s);
        copy.Bomb.CustomHtml = "";
        copy.Bomb.CustomScript = "";
        return copy;
    }
}
