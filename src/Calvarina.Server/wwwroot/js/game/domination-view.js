// Dominio: un pulsante per ogni squadra in partita per indicare chi ha conquistato il punto.
// Con la scadenza attiva la squadra che lo tiene deve ricliccare il suo pulsante per riconfermarlo.

import { api } from '../core/api.js';
import { $, escapeHtml, formatDuration, show, teamById } from '../core/dom.js';
import { toast } from '../core/toast.js';

let settings;
let buttonsKey = '';

export function initDomination(consoleState) {
    settings = consoleState.settings.domination;
    $('domination-buttons').addEventListener('click', async (event) => {
        const button = event.target.closest('button[data-team]');
        if (!button) return;
        try {
            await api.post('/api/console/domination', { teamId: Number(button.dataset.team) });
        } catch (err) {
            toast(err.message, 'Error');
        }
    });
}

export function renderDomination(snapshot) {
    const dom = snapshot.domination;
    if (!dom) return;
    const teamIds = Object.keys(dom.scores).map(Number);

    const key = teamIds.join(',');
    if (key !== buttonsKey) {
        buttonsKey = key;
        $('domination-buttons').innerHTML = teamIds.map(id => {
            const team = teamById(snapshot, id);
            return `<button class="domination-button" data-team="${id}" style="--team-color:${team?.color ?? '#555'}">${escapeHtml(team?.name ?? '?')}<span class="score"></span><span class="hint"></span></button>`;
        }).join('');
    }

    for (const button of $('domination-buttons').querySelectorAll('button[data-team]')) {
        const id = Number(button.dataset.team);
        const active = dom.holderTeamId === id;
        button.classList.toggle('active', active);
        button.querySelector('.score').textContent = `${dom.scores[id] ?? 0} punti`;
        button.querySelector('.hint').textContent = active && settings.decayEnabled ? 'tocca per riconfermare' : '';
    }

    const holder = teamById(snapshot, dom.holderTeamId);
    const box = $('domination-holder');
    box.textContent = holder ? `Dominio: ${holder.name}` : 'Punto libero';
    box.style.setProperty('--holder-color', holder?.color ?? '#334155');
}

export function tickDomination(snapshot, serverNow) {
    const decayAt = snapshot.domination?.decayAtMs;
    const visible = settings.decayEnabled && settings.decayTimerOnConsole && decayAt != null;
    show($('domination-decay'), visible);
    if (visible) $('domination-decay').textContent = `Il punto torna libero tra ${formatDuration(decayAt - serverNow)}`;
}
