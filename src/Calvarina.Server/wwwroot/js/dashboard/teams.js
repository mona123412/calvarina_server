// Gestione squadre: da 2 a infinite, nome e colore sempre diversi.

import { api } from '../core/api.js';
import { $, escapeHtml } from '../core/dom.js';
import { runAction } from '../core/toast.js';
import { store } from './store.js';

let renderedKey = '';

export function initTeams() {
    $('team-add').addEventListener('submit', async (event) => {
        event.preventDefault();
        const result = await runAction(api.post('/api/admin/teams', {
            name: $('team-add-name').value,
            color: $('team-add-color').value
        }));
        if (result) {
            $('team-add-name').value = '';
            $('team-add-color').value = randomColor();
        }
    });
    store.subscribe(render);
}

function render() {
    // Si ridisegna solo se le squadre o la fase cambiano, per non perdere le modifiche in corso.
    const key = JSON.stringify([store.teams, store.gameActive]);
    if (key === renderedKey) return;
    renderedKey = key;

    const locked = store.gameActive;
    $('teams-list').innerHTML = store.teams.map(t => `
        <div class="list-item team-row" data-id="${t.id}">
            <input type="color" value="${t.color}" ${locked ? 'disabled' : ''} />
            <input type="text" value="${escapeHtml(t.name)}" maxlength="24" ${locked ? 'disabled' : ''} />
            <button class="btn btn-ghost btn-small" data-action="save" ${locked ? 'disabled' : ''}>Salva</button>
            <button class="btn btn-danger btn-small" data-action="delete" ${locked || store.teams.length <= 2 ? 'disabled' : ''}>✕</button>
        </div>`).join('');

    for (const row of $('teams-list').querySelectorAll('.team-row')) {
        const id = row.dataset.id;
        row.querySelector('[data-action="save"]').onclick = () => runAction(api.put(`/api/admin/teams/${id}`, {
            name: row.querySelector('input[type="text"]').value,
            color: row.querySelector('input[type="color"]').value
        }));
        row.querySelector('[data-action="delete"]').onclick = () =>
            confirm('Eliminare la squadra? Le sue carte diventeranno neutre.') && runAction(api.del(`/api/admin/teams/${id}`));
    }
    for (const el of $('team-add').elements) el.disabled = locked;
}

function randomColor() {
    return '#' + Math.floor(Math.random() * 0xffffff).toString(16).padStart(6, '0');
}
