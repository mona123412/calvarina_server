namespace Calvarina.Contracts.Lobby;

/// <summary>
/// Normalizzazione degli identificativi delle carte: usata da server e telefoni,
/// così un confronto tra carte dà sempre lo stesso risultato ovunque.
/// </summary>
public static class CardIds
{
    public static string Normalize(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        Span<char> buffer = stackalloc char[raw.Length];
        int n = 0;
        foreach (char c in raw)
        {
            if (char.IsWhiteSpace(c) || c == ':') continue;
            buffer[n++] = char.ToUpperInvariant(c);
        }
        return new string(buffer[..n]);
    }

    public static bool AreEqual(string? a, string? b) =>
        string.Equals(Normalize(a), Normalize(b), StringComparison.Ordinal);
}
