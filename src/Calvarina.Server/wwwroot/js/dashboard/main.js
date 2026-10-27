// Dashboard: avvio dei moduli dopo il controllo della password.

import { requireAdmin, reloadOnUnauthorized } from '../core/auth-gate.js';
import { Realtime, bindConnectionBanner } from '../core/realtime.js';
import { watchForGameStart } from '../core/console-launcher.js';
import { toast } from '../core/toast.js';
import { store } from './store.js';
import { initGameControl } from './game-control.js';
import { initTeams } from './teams.js';
import { initModeSettings } from './mode-settings.js';
import { initDevices } from './devices.js';
import { initCards } from './cards.js';
import { initConsoleAccess } from './console-access.js';
import { initHistory, refreshHistory } from './history.js';

await requireAdmin();
reloadOnUnauthorized();

const realtime = new Realtime('dashboard');

initGameControl(realtime);
initTeams();
await initModeSettings();
initDevices();
await initCards();
await initConsoleAccess();
await initHistory();

let lastPhase = null;
realtime.on('snapshot', (snapshot) => {
    store.snapshot = snapshot;
    store.notify();
    if (snapshot.phase === 'Results' && lastPhase && lastPhase !== 'Results') refreshHistory();
    lastPhase = snapshot.phase;
});
realtime.on('gameEvent', (evt) => toast(evt.text, 'Info'));
realtime.on('notice', (n) => toast(n.text, n.level));

bindConnectionBanner(realtime);
watchForGameStart(realtime, 'dashboard');
realtime.connect();
