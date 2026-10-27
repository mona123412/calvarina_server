// Lobby: pagina pubblica con le informazioni della partita e i dispositivi delle squadre.
// Aprendola si esce dalla "bolla" admin (per rientrare in dashboard serve di nuovo la password).

import { api } from '../core/api.js';
import { $, escapeHtml, formatDuration } from '../core/dom.js';
import { MODE_LABELS, PHASE_LABELS, describeSettings } from '../core/labels.js';
import { Realtime, bindConnectionBanner } from '../core/realtime.js';
import { watchForGameStart } from '../core/console-launcher.js';

const realtime = new Realtime('lobby');
let snapshot = null;

api.post('/api/auth/logout').catch(() => { });

realtime.on('snapshot', (data) => {
    snapshot = data;
    render();
});

bindConnectionBanner(realtime);
watchForGameStart(realtime, 'lobby');
realtime.connect();
setInterval(renderTimer, 250);

function render() {
    const pill = $('phase-pill');
    pill.className = `pill pill-${snapshot.phase}`;
    pill.textContent = PHASE_LABELS[snapshot.phase];

    $('game-mode').textContent = MODE_LABELS[snapshot.settings.mode];
    $('game-details').innerHTML = describeSettings(snapshot.settings).map(l => `<li>${escapeHtml(l)}</li>`).join('');
    renderTeams();
    renderTimer();
}

function renderTeams() {
    $('teams').innerHTML = snapshot.teams.map(team => {
        const devices = snapshot.devices.filter(d => d.teamId === team.id);
        const lines = devices.length === 0
            ? '<div class="muted">Nessun dispositivo</div>'
            : devices.map(d => `
                <div class="device-line">
                    <span class="dot ${d.connected ? 'on' : 'off'}"></span>
                    <span>${escapeHtml(d.name)}</span>
                    ${d.ready ? '<span class="ready">PRONTO</span>' : ''}
                </div>`).join('');
        return `
            <div class="team-card" style="--team-color:${team.color}">
                <h3>${escapeHtml(team.name)} <span class="count">${devices.length} disp.</span></h3>
                ${lines}
            </div>`;
    }).join('');
}

function renderTimer() {
    const el = $('game-timer');
    if (!snapshot) return;
    const t = snapshot.timing;
    if (snapshot.phase === 'InGame' && t.endAtMs) {
        el.textContent = formatDuration(t.endAtMs - realtime.serverNow());
    } else if (snapshot.phase === 'Countdown' && t.startAtMs) {
        el.textContent = 'Inizio tra ' + Math.max(0, Math.ceil((t.startAtMs - realtime.serverNow()) / 1000));
    } else {
        el.textContent = '';
    }
    el.classList.toggle('hidden', el.textContent === '');
}
