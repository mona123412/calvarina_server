namespace Calvarina.Nfc.Protocol;

/// <summary>
/// Ricava l'identificativo di una carta con la stessa logica del telefono, usando solo
/// una funzione "transmit" (invia APDU, ricevi risposta). Indipendente dal tipo di lettore.
///
/// Priorità: 1) telefono in emulazione HCE (record Text del nostro AID),
/// 2) carta fisica con un record NDEF Text, 3) UID hardware.
/// </summary>
public static class CardIdentifierResolver
{
    /// <summary>APDU "pseudo" PC/SC per leggere l'UID della carta.</summary>
    public static readonly byte[] GetUidApdu = { 0xFF, 0xCA, 0x00, 0x00, 0x00 };

    public static string? Resolve(Func<byte[], byte[]?> transmit)
    {
        return Safe(() => TryReadEmulatedCard(transmit))
               ?? Safe(() => TryReadType2Ndef(transmit))
               ?? Safe(() => TryReadUid(transmit));
    }

    private static string? TryReadEmulatedCard(Func<byte[], byte[]?> transmit)
    {
        if (!NfcProtocol.IsSuccess(transmit(NfcProtocol.SelectAid))) return null;
        if (!NfcProtocol.IsSuccess(transmit(NfcProtocol.SelectNdef))) return null;

        var header = transmit(NfcProtocol.ReadBinary(0, 2));
        if (!NfcProtocol.IsSuccess(header) || header!.Length < 4) return null;
        int length = (header[0] << 8) | header[1];
        if (length <= 0 || length > 250) return null;

        var body = transmit(NfcProtocol.ReadBinary(2, length));
        if (!NfcProtocol.IsSuccess(body) || body!.Length < length + 2) return null;
        return NdefTextCodec.TryDecodeFromRawRecord(body, length);
    }

    /// <summary>Tag NFC Forum Type 2 (NTAG/Ultralight): legge le pagine dati dalla 4 in poi.</summary>
    private static string? TryReadType2Ndef(Func<byte[], byte[]?> transmit)
    {
        var data = new List<byte>();
        for (int page = 4; page < 4 + 4 * 12; page += 4)
        {
            var response = transmit(new byte[] { 0xFF, 0xB0, 0x00, (byte)page, 0x10 });
            if (!NfcProtocol.IsSuccess(response) || response!.Length < 3) break;
            data.AddRange(response.AsSpan(0, response.Length - 2).ToArray());
            if (data.Contains(0xFE)) break; // terminatore TLV raggiunto
        }
        return data.Count == 0 ? null : NdefTextCodec.TryDecodeFromTlvArea(data.ToArray());
    }

    private static string? TryReadUid(Func<byte[], byte[]?> transmit)
    {
        var response = transmit(GetUidApdu);
        if (!NfcProtocol.IsSuccess(response) || response!.Length <= 2) return null;
        return UidFormatter.FromHardwareBytes(response.AsSpan(0, response.Length - 2).ToArray());
    }

    private static string? Safe(Func<string?> read)
    {
        try
        {
            var value = read();
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();
        }
        catch
        {
            return null;
        }
    }
}
