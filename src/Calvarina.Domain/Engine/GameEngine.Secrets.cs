using Calvarina.Contracts.Realtime.Messages;
using Calvarina.Contracts.State;
using Calvarina.Domain.Modes;

namespace Calvarina.Domain.Engine;

/// <summary>Dati riservati: codici per la dashboard, per un singolo telefono o per una pagina game.</summary>
public sealed partial class GameEngine
{
    public GameSecrets GetSecrets() => Run(() =>
        IsGameActive && _mode != null ? _mode.GetSecrets() : new GameSecrets());

    /// <summary>Ciò che solo questo telefono deve vedere (es. il codice della sua bandiera).</summary>
    public PrivateInfoMessage GetPrivateInfo(int deviceId) => Run(() =>
    {
        var info = new PrivateInfoMessage { GameId = GameId };
        if (IsGameActive && _mode != null && _devices.Get(deviceId) is { } device && IsParticipant(device.TeamId))
            _mode.FillPrivateInfo(device, info);
        return info;
    });

    /// <summary>
    /// Codice della pagina game identificata da <paramref name="pageKey"/>: alla prima richiesta
    /// la modalità può creare una nuova bandiera per quella pagina.
    /// </summary>
    public SecretCodeDto? GetConsoleFlag(string? pageKey) => Run(() =>
    {
        var key = (pageKey ?? "").Trim();
        if (!IsGameActive || _mode == null || key.Length is 0 or > 64) return null;
        return _mode.GetConsoleFlag(key);
    });
}
