namespace Calvarina.Nfc.Protocol;

/// <summary>
/// Costanti del mini-protocollo APDU "NDEF Type 4 Tag" (ISO 7816-4 su ISO-DEP)
/// usato sia per leggere una carta/telefono emulato sia per emularne uno.
/// </summary>
public static class NfcProtocol
{
    /// <summary>AID (Application Identifier) del nostro "Tag Type 4" virtuale.</summary>
    public const string AidHex = "D2760000850101";

    public static readonly byte[] SelectAid = { 0x00, 0xA4, 0x04, 0x00, 0x07, 0xD2, 0x76, 0x00, 0x00, 0x85, 0x01, 0x01 };
    public static readonly byte[] SelectCc = { 0x00, 0xA4, 0x00, 0x0C, 0x02, 0xE1, 0x03 };
    public static readonly byte[] SelectNdef = { 0x00, 0xA4, 0x00, 0x0C, 0x02, 0xE1, 0x04 };

    public static readonly byte[] StatusSuccess = { 0x90, 0x00 };
    public static readonly byte[] StatusFileNotFound = { 0x6A, 0x82 };

    /// <summary>Costruisce un comando READ BINARY.</summary>
    public static byte[] ReadBinary(int offset, int length) =>
        new byte[] { 0x00, 0xB0, (byte)((offset >> 8) & 0xFF), (byte)(offset & 0xFF), (byte)length };

    public static bool IsSuccess(byte[]? response) =>
        response != null && response.Length >= 2 &&
        response[^2] == StatusSuccess[0] && response[^1] == StatusSuccess[1];
}
