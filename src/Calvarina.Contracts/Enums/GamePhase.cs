using System.Text.Json.Serialization;

namespace Calvarina.Contracts.Enums;

/// <summary>Fase globale della partita, decisa sempre dal server.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<GamePhase>))]
public enum GamePhase
{
    /// <summary>Attesa: i dispositivi entrano e scelgono la squadra.</summary>
    Lobby,
    /// <summary>Partita avviata dall'admin: verifica carte squadra e conferma "pronto".</summary>
    PreGame,
    /// <summary>Tutti pronti: conto alla rovescia sincronizzato verso un istante preciso.</summary>
    Countdown,
    /// <summary>Partita in corso.</summary>
    InGame,
    /// <summary>Partita finita: si mostrano i risultati.</summary>
    Results
}
