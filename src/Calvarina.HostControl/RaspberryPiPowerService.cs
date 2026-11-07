using Microsoft.Extensions.Logging;

namespace Calvarina.HostControl;

/// <summary>
/// Spegne il Raspberry Pi con <c>/sbin/shutdown -h now</c>. Il server deve girare come root
/// oppure avere il permesso sudo senza password per quel solo comando (vedi README).
/// </summary>
public sealed class RaspberryPiPowerService : IHostPowerService
{
    private const string ShutdownCommand = "/sbin/shutdown";

    private readonly ILogger<RaspberryPiPowerService> _logger;
    private readonly Lazy<string?> _model = new(RaspberryPiDetector.ReadModel);
    private int _shuttingDown;

    public RaspberryPiPowerService(ILogger<RaspberryPiPowerService> logger) => _logger = logger;

    public HostPowerInfo GetInfo() => new(_model.Value != null, _model.Value);

    public async Task<ShutdownResult> ShutdownAsync(TimeSpan delay)
    {
        if (_model.Value == null)
            return ShutdownResult.Fail("Lo spegnimento è disponibile solo quando il server gira su un Raspberry Pi.");

        var command = await FindCommandAsync();
        if (command == null)
            return ShutdownResult.Fail("Il server non ha il permesso di spegnere il Raspberry: aggiungi la regola sudo indicata nel README del server.");

        if (Interlocked.Exchange(ref _shuttingDown, 1) == 1)
            return ShutdownResult.Success("Spegnimento già in corso.");

        _logger.LogWarning("Spegnimento del Raspberry richiesto dalle impostazioni");
        _ = Task.Run(async () =>
        {
            await Task.Delay(delay);
            int exitCode = await CommandRunner.RunAsync(command.Value.File, command.Value.Args);
            if (exitCode == 0) return;
            _logger.LogError("Spegnimento non riuscito (codice {ExitCode})", exitCode);
            Interlocked.Exchange(ref _shuttingDown, 0);
        });
        return ShutdownResult.Success("Il Raspberry si spegne tra pochi secondi.");
    }

    /// <summary>Come root si spegne direttamente; altrimenti con sudo, solo se non chiede la password.</summary>
    private static async Task<(string File, string[] Args)?> FindCommandAsync()
    {
        if (Environment.UserName == "root") return (ShutdownCommand, new[] { "-h", "now" });
        // "sudo -n -l comando" verifica soltanto il permesso, senza mai chiedere la password.
        if (await CommandRunner.RunAsync("sudo", "-n", "-l", ShutdownCommand) == 0)
            return ("sudo", new[] { "-n", ShutdownCommand, "-h", "now" });
        return null;
    }
}
