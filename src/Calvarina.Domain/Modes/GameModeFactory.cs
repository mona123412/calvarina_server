using Calvarina.Contracts.Enums;
using Calvarina.Domain.Modes.Bomb;
using Calvarina.Domain.Modes.CaptureFlag;
using Calvarina.Domain.Modes.Deathmatch;
using Calvarina.Domain.Modes.Domination;

namespace Calvarina.Domain.Modes;

/// <summary>Unico punto in cui si sceglie la classe di una modalità: per aggiungerne una nuova basta un case.</summary>
public static class GameModeFactory
{
    public static GameModeBase Create(GameMode mode, IModeContext context) => mode switch
    {
        GameMode.Deathmatch => new DeathmatchMode(context),
        GameMode.CaptureFlag => new CaptureFlagMode(context),
        GameMode.Domination => new DominationMode(context),
        GameMode.Bomb => new BombMode(context),
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Modalità sconosciuta")
    };
}
