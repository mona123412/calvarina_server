namespace Calvarina.Nfc.Protocol;

/// <summary>
/// Formattazione dell'UID hardware. Telefono e lettore USB usano la stessa regola
/// (byte invertiti, esadecimale maiuscolo senza separatori), così la stessa carta
/// letta da dispositivi diversi produce sempre lo stesso identificativo.
/// </summary>
public static class UidFormatter
{
    public static string FromHardwareBytes(byte[]? idBytes)
    {
        if (idBytes == null || idBytes.Length == 0) return "";
        var copy = (byte[])idBytes.Clone();
        Array.Reverse(copy);
        return Convert.ToHexString(copy);
    }
}
