namespace Calvarina.HostControl;

/// <summary>Cosa si può fare con il dispositivo del server.</summary>
/// <param name="CanShutdown">True solo su Raspberry Pi.</param>
/// <param name="DeviceModel">Modello rilevato (es. "Raspberry Pi 4 Model B Rev 1.4"), null se non è un Raspberry.</param>
public sealed record HostPowerInfo(bool CanShutdown, string? DeviceModel);
