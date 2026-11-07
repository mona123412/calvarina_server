namespace Calvarina.HostControl;

/// <summary>Spegnimento del dispositivo su cui gira il server.</summary>
public interface IHostPowerService
{
    HostPowerInfo GetInfo();

    /// <summary>
    /// Controlla di avere il permesso e programma lo spegnimento dopo <paramref name="delay"/>
    /// (così la risposta arriva alla pagina prima che il server si fermi).
    /// </summary>
    Task<ShutdownResult> ShutdownAsync(TimeSpan delay);
}
