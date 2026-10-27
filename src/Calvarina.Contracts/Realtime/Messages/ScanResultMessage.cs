using Calvarina.Contracts.Enums;

namespace Calvarina.Contracts.Realtime.Messages;

public class ScanResultMessage
{
    /// <summary>Quale azione ha generato l'esito: flagScan, teamCheckIn, bombArmScan.</summary>
    public string Action { get; set; } = "";
    public ScanOutcome Outcome { get; set; }
    public string Message { get; set; } = "";
}
