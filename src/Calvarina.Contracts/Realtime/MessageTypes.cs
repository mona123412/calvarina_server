namespace Calvarina.Contracts.Realtime;

/// <summary>Nomi dei messaggi WebSocket. Unica fonte di verità per server, telefono e pagine web.</summary>
public static class MessageTypes
{
    // ── client → server ──
    public const string Hello = "hello";
    public const string TimePing = "timePing";
    public const string Join = "join";
    public const string Leave = "leave";
    public const string SetReady = "setReady";
    public const string TeamCheckIn = "teamCheckIn";
    public const string CancelCountdown = "cancelCountdown";
    public const string EmergencyStop = "emergencyStop";
    public const string ReportDeath = "reportDeath";
    public const string FlagScan = "flagScan";
    public const string BombArmScan = "bombArmScan";
    public const string CardsAck = "cardsAck";
    public const string CardsUpload = "cardsUpload";

    // ── server → client ──
    public const string Welcome = "welcome";
    public const string TimePong = "timePong";
    public const string Joined = "joined";
    public const string JoinRejected = "joinRejected";
    public const string Snapshot = "snapshot";
    public const string CardsPush = "cardsPush";
    public const string CardsRequest = "cardsRequest";
    public const string Kicked = "kicked";
    public const string ScanResult = "scanResult";
    public const string Notice = "notice";
    public const string GameEvent = "gameEvent";
    public const string PrivateInfo = "privateInfo";
}
