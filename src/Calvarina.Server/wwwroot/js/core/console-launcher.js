// Apre automaticamente la pagina "game" quando una partita viene avviata,
// se la pagina di origine è abilitata nelle impostazioni "Accesso pagine".

import { api } from './api.js';

const ACTIVE_PHASES = ['PreGame', 'Countdown', 'InGame'];

export function watchForGameStart(realtime, origin) {
    let attemptedGameId = null;

    realtime.on('snapshot', async (snapshot) => {
        if (!ACTIVE_PHASES.includes(snapshot.phase)) return;
        const access = snapshot.settings.pageAccess;
        const enabled = origin === 'lobby' ? access.openFromLobby : access.openFromDashboard;
        if (!enabled || attemptedGameId === snapshot.gameId) return;

        attemptedGameId = snapshot.gameId;
        try {
            await api.post('/api/console/claim', { origin });
            location.href = 'game.html';
        } catch {
            // Questo dispositivo non è autorizzato come console: resta sulla pagina attuale.
        }
    });
}
