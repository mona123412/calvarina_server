using Calvarina.Contracts.Enums;

namespace Calvarina.Contracts.Settings;

/// <summary>Prova sulla pagina game (innesco o disinnesco) e le sue opzioni.</summary>
public class BombChallengeDto
{
    public BombChallengeMethod Method { get; set; } = BombChallengeMethod.HoldButton;
    /// <summary>Tasto da tenere premuto: secondi.</summary>
    public int HoldSeconds { get; set; } = 10;
    /// <summary>Minigiochi: difficoltà (es. quanti simboli da ricordare).</summary>
    public int Level { get; set; } = 6;
    /// <summary>Minigioco personalizzato: parte grafica (HTML).</summary>
    public string CustomHtml { get; set; } = "";
    /// <summary>Minigioco personalizzato: logica (JavaScript).</summary>
    public string CustomScript { get; set; } = "";
}
