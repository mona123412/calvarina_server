namespace Calvarina.HostControl;

/// <summary>Riconosce un Raspberry Pi dal modello scritto dal firmware nel device tree di Linux.</summary>
public static class RaspberryPiDetector
{
    private static readonly string[] ModelFiles = { "/proc/device-tree/model", "/sys/firmware/devicetree/base/model" };

    /// <summary>Il modello del Raspberry Pi, oppure null se il server non gira su un Raspberry.</summary>
    public static string? ReadModel()
    {
        if (!OperatingSystem.IsLinux()) return null;
        foreach (var file in ModelFiles)
        {
            try
            {
                if (!File.Exists(file)) continue;
                var model = File.ReadAllText(file).TrimEnd('\0', ' ', '\n');
                if (model.Contains("Raspberry Pi", StringComparison.OrdinalIgnoreCase)) return model;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        return null;
    }
}
