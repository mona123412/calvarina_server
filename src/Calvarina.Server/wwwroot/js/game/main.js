// Pagina game (console di gioco). Si entra solo con il biglietto rilasciato da lobby/dashboard;
// a partita finita si torna subito alla pagina di partenza.

import { api } from '../core/api.js';
import { $, formatDuration, show } from '../core/dom.js';
import { MODE_LABELS, PHASE_LABELS } from '../core/labels.js';
import { Realtime, bindConnectionBanner } from '../core/realtime.js';
import { runAction, toast } from '../core/toast.js';
import { playAlarm, unlockAudio } from './alarm.js';
import { renderPreGame } from './pregame-view.js';
import { renderCountdown } from './countdown-view.js';
import { initDomination, renderDomination, tickDomination } from './domination-view.js';
import { initBomb, renderBomb, tickBomb } from './bomb-view.js';
import { renderFlagBox } from './flag-view.js';
import { renderScoreboard } from './scoreboard-view.js';

let state;
try {
    state = await api.get('/api/console/state');
} catch {
    show($('denied'), true);
    throw new Error('Accesso negato alla pagina di gioco');
}

const origin = state.origin === 'dashboard' ? 'dashboard.html' : 'index.html';
const realtime = new Realtime('game');
let snapshot = null;

const VIEWS = ['view-pregame', 'view-countdown', 'view-domination', 'view-bomb', 'view-scoreboard'];

$('btn-emergency').onclick = () =>
    confirm('ARRESTO DI EMERGENZA: la partita verrà annullata. Confermi?') && runAction(api.post('/api/console/emergency'));
$('btn-cancel-countdown').onclick = () => runAction(api.post('/api/console/cancel-countdown'));

unlockAudio();
initDomination(state);
initBomb(state);

realtime.on('snapshot', (data) => {
    snapshot = data;
    if (snapshot.gameId !== state.gameId || snapshot.phase === 'Results' || snapshot.phase === 'Lobby') {
        location.href = origin;
        return;
    }
    render();
});
realtime.on('gameEvent', (evt) => {
    toast(evt.text, 'Info');
    if (evt.kind === 'bombArmed' && state.settings.bomb.alarmOnConsole) playAlarm();
});
realtime.on('notice', (n) => toast(n.text, n.level));

bindConnectionBanner(realtime);
realtime.connect();
setInterval(tick, 100);

function activeView() {
    if (snapshot.phase === 'PreGame') return 'view-pregame';
    if (snapshot.phase === 'Countdown') return 'view-countdown';
    if (snapshot.settings.mode === 'Domination') return 'view-domination';
    if (snapshot.settings.mode === 'Bomb') return 'view-bomb';
    return 'view-scoreboard';
}

function render() {
    $('game-mode').textContent = MODE_LABELS[snapshot.settings.mode];
    $('game-phase').textContent = PHASE_LABELS[snapshot.phase];

    const view = activeView();
    for (const id of VIEWS) show($(id), id === view);

    renderFlagBox(snapshot);
    if (view === 'view-pregame') renderPreGame(snapshot);
    if (view === 'view-domination') renderDomination(snapshot);
    if (view === 'view-bomb') renderBomb(snapshot);
    if (view === 'view-scoreboard') renderScoreboard(snapshot);
    tick();
}

function tick() {
    if (!snapshot) return;
    const now = realtime.serverNow();
    const t = snapshot.timing;

    let clock = formatDuration(t.remainingMs);
    if (snapshot.phase === 'InGame' && t.endAtMs) clock = formatDuration(t.endAtMs - now);
    if (snapshot.phase === 'InGame' && snapshot.settings.mode === 'Bomb' && snapshot.bomb?.status === 'Armed') clock = '';
    $('game-clock').textContent = clock;

    if (snapshot.phase === 'Countdown') renderCountdown(snapshot, now);
    if (snapshot.phase === 'InGame' && snapshot.settings.mode === 'Domination') tickDomination(snapshot, now);
    if (snapshot.phase === 'InGame' && snapshot.settings.mode === 'Bomb') tickBomb(snapshot, now);
}
