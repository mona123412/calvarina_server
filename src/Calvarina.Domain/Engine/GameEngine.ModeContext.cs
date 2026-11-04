using Calvarina.Contracts.Enums;
using Calvarina.Contracts.Realtime.Messages;
using Calvarina.Contracts.Settings;
using Calvarina.Domain.Cards;
using Calvarina.Domain.Devices;
using Calvarina.Domain.Modes;
using Calvarina.Domain.Teams;

namespace Calvarina.Domain.Engine;

public sealed partial class GameEngine
{
    /// <summary>
    /// Adattatore che espone alle modalità solo ciò che serve (vedi <see cref="IModeContext"/>).
    /// Viene chiamato sempre dentro il lock del motore.
    /// </summary>
    private sealed class ModeContext : IModeContext
    {
        private readonly GameEngine _engine;

        public ModeContext(GameEngine engine) => _engine = engine;

        public GameSettingsDto Settings => _engine._activeSettings;
        public IReadOnlyList<Team> Participants => _engine._participants;
        public IEnumerable<Device> ParticipantDevices => _engine._devices.All.Where(d => _engine.IsParticipant(d.TeamId));
        public CardCatalog Cards => _engine._cards;

        public void Finish(GameEndReason reason) => _engine.Finish(reason, valid: true);
        public void StopRound() => _engine.StopRoundCore();
        public void SuspendGameClock() => _engine._timer.Suspend();
        public void Publish(GameEventMessage evt) => _engine.Publish(evt);
        public void MarkChanged() => _engine.MarkChanged();
    }
}
