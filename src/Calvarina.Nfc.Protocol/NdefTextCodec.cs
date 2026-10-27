using System.Text;

namespace Calvarina.Nfc.Protocol;

/// <summary>
/// Codifica/decodifica di un NDEF "Text Record" (TNF=Well Known, Type='T', "short record").
/// Logica pura condivisa da lettore ed emulatore.
/// </summary>
public static class NdefTextCodec
{
    /// <summary>Costruisce il record NDEF di tipo Text con il testo indicato.</summary>
    public static byte[] Encode(string text, string lang = "en")
    {
        byte[] langBytes = Encoding.UTF8.GetBytes(lang);
        byte[] textBytes = Encoding.UTF8.GetBytes(text);
        int payloadLen = 1 + langBytes.Length + textBytes.Length;

        byte[] record = new byte[4 + payloadLen];
        record[0] = 0xD1; // MB=1, ME=1, SR=1, TNF=1 (Well Known)
        record[1] = 0x01; // Type Length = 1
        record[2] = (byte)payloadLen;
        record[3] = 0x54; // Type = 'T'
        record[4] = (byte)langBytes.Length;
        Array.Copy(langBytes, 0, record, 5, langBytes.Length);
        Array.Copy(textBytes, 0, record, 5 + langBytes.Length, textBytes.Length);
        return record;
    }

    /// <summary>Decodifica un record Text a partire da type+payload separati. Null se non valido.</summary>
    public static string? TryDecodeFromTypeAndPayload(byte[]? type, byte[]? payload)
    {
        if (type == null || type.Length != 1 || type[0] != 0x54) return null;
        if (payload == null || payload.Length == 0) return null;

        int langLen = payload[0] & 0x3F;
        if (1 + langLen >= payload.Length) return null;

        int textLen = payload.Length - 1 - langLen;
        return textLen <= 0 ? null : Encoding.UTF8.GetString(payload, 1 + langLen, textLen);
    }

    /// <summary>Decodifica un record Text "short record" completo (header di 4 byte + payload).</summary>
    public static string? TryDecodeFromRawRecord(byte[]? record, int ndefLength)
    {
        if (record == null || record.Length < 5) return null;
        if (record[0] != 0xD1 || record[1] != 0x01 || record[3] != 0x54) return null;

        int langLen = record[4] & 0x3F;
        if (5 + langLen >= record.Length) return null;

        int textLen = ndefLength - 5 - langLen;
        if (textLen <= 0 || 5 + langLen + textLen > record.Length) return null;

        return Encoding.UTF8.GetString(record, 5 + langLen, textLen);
    }

    /// <summary>
    /// Cerca il primo messaggio NDEF dentro un'area dati TLV (come quella di un tag NFC Forum Type 2,
    /// es. NTAG/Ultralight dalla pagina 4 in poi) e ne decodifica il primo record Text.
    /// </summary>
    public static string? TryDecodeFromTlvArea(byte[] data)
    {
        int i = 0;
        while (i < data.Length)
        {
            byte tag = data[i++];
            if (tag == 0x00) continue;          // NULL TLV
            if (tag == 0xFE || i >= data.Length) return null; // Terminator

            int len = data[i++];
            if (len == 0xFF)
            {
                if (i + 1 >= data.Length) return null;
                len = (data[i] << 8) | data[i + 1];
                i += 2;
            }

            if (tag == 0x03)
            {
                if (i + len > data.Length) return null;
                var record = data.AsSpan(i, len).ToArray();
                return TryDecodeFromRawRecord(record, len);
            }
            i += len;
        }
        return null;
    }
}
