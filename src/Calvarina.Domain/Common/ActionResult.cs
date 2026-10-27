namespace Calvarina.Domain.Common;

/// <summary>Esito semplice di un'operazione: riuscita o fallita con un messaggio leggibile.</summary>
public readonly record struct ActionResult(bool Ok, string Message)
{
    public static ActionResult Success(string message = "") => new(true, message);
    public static ActionResult Fail(string message) => new(false, message);
}
