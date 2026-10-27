// Controllo della partita: avvio, fine, emergenza, timer, codici segreti e risultato.

import { api } from '../core/api.js';
import { $, escapeHtml, formatDuration, show, teamById } from '../core/dom.js';
import { MODE_LABELS, PHASE_LABELS, REASON_LABELS } from '../core/labels.js';
import { runAction } from '../core/toast.js';
import { store } from './store.js';

let realtime;
let secretsGameId = null;

export function initGameControl(rt) {
    realtime = rt;
    $('btn-start').onclick = () => runAction(api.post('/api/admin/game/start'));
    $('btn-end').onclick = () => confirm('Terminare la partita adesso? Il risultato sarà valido.') && runAction(api.post('/api/admin/game/end'));
    $('btn-emergency').onclick = () => confirm('Arresto di emergenza? La partita verrà annullata.') && runAction(api.post('/api/admin/game/emergency'));
    $('btn-cancel-countdown').onclick = () => runAction(api.post('/api/admin/game/cancel-countdown'));
    $('btn-lobby').onclick = () => runAction(api.post('/api/admin/game/lobby'));
    store.subscribe(render);
    setInterval(renderClock, 250);
}

function render() {
    const s = store.snapshot;
    const pill = $('phase-pill');
    pill.className = `pill pill-${s.phase}`;
    pill.textContent = PHASE_LABELS[s.phase];

    const players = s.devices.filter(d => d.connected).length;
    $('game-summary').textContent = `${MODE_LABELS[s.settings.mode]} · ${s.settings.durationMinutes} min · ${players} dispositivi collegati`;

    show($('btn-start'), s.phase === 'Lobby' || s.phase === 'Results');
    show($('btn-cancel-countdown'), s.phase === 'Countdown');
    show($('btn-end'), s.phase === 'InGame');
    show($('btn-emergency'), store.gameActive);
    show($('btn-lobby'), s.phase === 'PreGame' || s.phase === 'Countdown' || s.phase === 'Results');
    $('btn-lobby').textContent = s.phase === 'Results' ? 'Chiudi risultati' : 'Annulla partita';

    renderSecrets(s);
    renderResults(s);
    renderClock();
}

function renderClock() {
    const s = store.snapshot;
    if (!s) return;
    const t = s.timing;
    let text = formatDuration(t.remainingMs);
    if (s.phase === 'Countdown' && t.startAtMs) text = 'Via tra ' + Math.max(0, Math.ceil((t.startAtMs - realtime.serverNow()) / 1000));
    else if (s.phase === 'InGame' && s.bomb?.status === 'Armed' && s.bomb.explodeAtMs) text = '💣 ' + formatDuration(s.bomb.explodeAtMs - realtime.serverNow());
    else if (s.phase === 'InGame' && t.endAtMs) text = formatDuration(t.endAtMs - realtime.serverNow());
    $('game-clock').textContent = text;
}

/** I codici (bandiere/bomba senza NFC) si scaricano una volta per partita e restano visibili solo qui. */
async function renderSecrets(s) {
    const box = $('secrets');
    const needsCodes = (s.settings.mode === 'CaptureFlag' && !s.settings.captureFlag.useNfc)
        || (s.settings.mode === 'Bomb' && !s.settings.bomb.useNfc);
    if (!store.gameActive || !needsCodes) {
        show(box, false);
        secretsGameId = null;
        return;
    }
    if (secretsGameId === s.gameId) return;
    secretsGameId = s.gameId;

    try {
        const secrets = await api.get('/api/admin/game/secrets');
        const items = secrets.flagCodes.map(c => {
            const team = teamById(s, c.teamId);
            return `<div class="row"><span class="swatch" style="background:${team?.color ?? '#94a3b8'}"></span>${escapeHtml(c.label)}: <span class="code">${escapeHtml(c.code)}</span></div>`;
        });
        if (secrets.bombArmCode) items.push(`<div>Codice di innesco bomba: <span class="code">${escapeHtml(secrets.bombArmCode)}</span></div>`);
        box.innerHTML = `<div class="section-label">Codici segreti di questa partita</div>${items.join('')}`;
        show(box, items.length > 0);
    } catch {
        secretsGameId = null;
    }
}

function renderResults(s) {
    const box = $('results');
    const r = s.results;
    if (s.phase !== 'Results' || !r) {
        show(box, false);
        return;
    }
    const rows = r.teams.map(t => `
        <tr>
            <td><span class="swatch" style="background:${t.color}"></span> ${escapeHtml(t.name)}</td>
            <td>${t.score}</td><td>${t.deaths}</td><td>${t.captures}</td>
        </tr>`).join('');
    box.innerHTML = `
        <div class="result-box">
            <div class="result-winner">${escapeHtml(r.summary)}</div>
            <div class="muted">${REASON_LABELS[r.reason] ?? r.reason} · ${formatDuration(r.durationSeconds * 1000)}</div>
            <table style="margin-top:0.5rem">
                <thead><tr><th>Squadra</th><th>${escapeHtml(r.scoreLabel)}</th><th>Morti</th><th>Catture</th></tr></thead>
                <tbody>${rows}</tbody>
            </table>
        </div>`;
    show(box, true);
}
