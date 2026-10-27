using Calvarina.Nfc.Protocol;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PCSC;
using PCSC.Exceptions;

namespace Calvarina.NfcReader;

/// <summary>
/// Controlla di continuo (ogni 300 ms) i lettori PC/SC collegati. Quando una carta viene
/// appoggiata ne ricava l'identificativo con <see cref="CardIdentifierResolver"/> e solleva
/// <see cref="CardRead"/>. Il lettore può essere collegato/scollegato a programma avviato.
/// </summary>
public sealed class PcscNfcReaderService : BackgroundService, INfcReaderService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(300);
    private static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(5);

    private readonly ILogger<PcscNfcReaderService> _logger;
    private readonly Dictionary<string, string?> _lastCardByReader = new();
    private readonly List<TaskCompletionSource<string?>> _waiters = new();
    private readonly object _waitersLock = new();

    public PcscNfcReaderService(ILogger<PcscNfcReaderService> logger) => _logger = logger;

    public bool IsAvailable => ReaderName != null;
    public string? ReaderName { get; private set; }
    public event Action<string>? CardRead;

    public async Task<string?> WaitForCardAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        if (!IsAvailable) return null;
        var tcs = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_waitersLock) _waiters.Add(tcs);
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(timeout);
        await using (timeoutCts.Token.Register(() => tcs.TrySetResult(null)))
        {
            var result = await tcs.Task;
            lock (_waitersLock) _waiters.Remove(tcs);
            return result;
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var context = ContextFactory.Instance.Establish(SCardScope.System);
                while (!stoppingToken.IsCancellationRequested)
                {
                    PollReaders(context);
                    await Task.Delay(PollInterval, stoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                // Nessun servizio PC/SC o nessun lettore: si riprova più tardi senza disturbare.
                if (ReaderName != null) _logger.LogWarning("Lettore NFC non più disponibile: {Message}", ex.Message);
                ReaderName = null;
                try { await Task.Delay(RetryInterval, stoppingToken); }
                catch (OperationCanceledException) { break; }
            }
        }
    }

    private void PollReaders(ISCardContext context)
    {
        string[] readers;
        try { readers = context.GetReaders() ?? Array.Empty<string>(); }
        catch (PCSCException) { readers = Array.Empty<string>(); }

        var previous = ReaderName;
        ReaderName = readers.FirstOrDefault();
        if (ReaderName != previous && ReaderName != null)
            _logger.LogInformation("Lettore NFC rilevato: {Reader}", ReaderName);

        foreach (var name in readers)
        {
            var uid = TryReadCard(context, name);
            _lastCardByReader.TryGetValue(name, out var last);
            _lastCardByReader[name] = uid;
            if (uid != null && uid != last) OnCard(uid);
        }
    }

    private static string? TryReadCard(ISCardContext context, string readerName)
    {
        try
        {
            using var reader = context.ConnectReader(readerName, SCardShareMode.Shared, SCardProtocol.Any);
            return CardIdentifierResolver.Resolve(apdu =>
            {
                var buffer = new byte[258];
                int received = reader.Transmit(apdu, buffer);
                return buffer.AsSpan(0, received).ToArray();
            });
        }
        catch (PCSCException)
        {
            return null; // nessuna carta appoggiata
        }
    }

    private void OnCard(string uid)
    {
        _logger.LogInformation("Carta letta dal lettore del server: {Uid}", uid);
        List<TaskCompletionSource<string?>> waiters;
        lock (_waitersLock)
        {
            waiters = _waiters.ToList();
            _waiters.Clear();
        }
        foreach (var w in waiters) w.TrySetResult(uid);
        if (waiters.Count == 0) CardRead?.Invoke(uid);
    }
}
