namespace Calvarina.NfcReader;

/// <summary>Lettore NFC del server. Può non esserci: in quel caso <see cref="IsAvailable"/> è false.</summary>
public interface INfcReaderService
{
    bool IsAvailable { get; }
    string? ReaderName { get; }

    /// <summary>Sollevato a ogni carta appoggiata al lettore (identificativo già normalizzato).</summary>
    event Action<string>? CardRead;

    /// <summary>Attende la prossima carta appoggiata. Null se scade il tempo o non c'è un lettore.</summary>
    Task<string?> WaitForCardAsync(TimeSpan timeout, CancellationToken ct = default);
}
