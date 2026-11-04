namespace Calvarina.Contracts.Realtime.Messages;

public static class GameEventKinds
{
    public const string FlagCaptured = "flagCaptured";
    public const string DominationChanged = "dominationChanged";
    public const string BombArming = "bombArming";
    public const string BombArmed = "bombArmed";
    public const string BombDefused = "bombDefused";
    public const string BombExploded = "bombExploded";
    public const string CountdownCancelled = "countdownCancelled";
    public const string RoundStopped = "roundStopped";
    public const string EmergencyStop = "emergencyStop";
}
