// Dominio: un pulsante per ogni squadra in partita per indicare chi ha conquistato il punto.

import { api } from '../core/api.js';
import { $, escapeHtml, teamById } from '../core/dom.js';
import { toast } from '../core/toast.js';

let buttonsKey = '';

export function initDomination() {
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
            return `<button class="domination-button" data-team="${id}" style="--team-color:${team?.color ?? '#555'}">${escapeHtml(team?.name ?? '?')}<span class="score"></span></button>`;
        }).join('') + '<button class="domination-button release" data-team="0">Punto libero</button>';
    }

    for (const button of $('domination-buttons').querySelectorAll('button[data-team]')) {
        const id = Number(button.dataset.team);
        button.classList.toggle('active', dom.holderTeamId === id || (id === 0 && dom.holderTeamId == null));
        const score = button.querySelector('.score');
        if (score) score.textContent = `${dom.scores[id] ?? 0} punti`;
    }

    const holder = teamById(snapshot, dom.holderTeamId);
    const box = $('domination-holder');
    box.textContent = holder ? `Dominio: ${holder.name}` : 'Punto libero';
    box.style.setProperty('--holder-color', holder?.color ?? '#334155');
}
