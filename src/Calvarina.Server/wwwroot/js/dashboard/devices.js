// Dispositivi collegati: stato, carte ricevute, espulsione e prelievo delle carte salvate sul telefono.

import { api } from '../core/api.js';
import { $, escapeHtml, teamById } from '../core/dom.js';
import { deviceStat } from '../core/labels.js';
import { runAction, toast } from '../core/toast.js';
import { store } from './store.js';

export function initDevices() {
    store.subscribe(render);
}

function render() {
    const s = store.snapshot;
    const list = $('devices-list');
    if (s.devices.length === 0) {
        list.innerHTML = '<div class="empty">Nessun dispositivo nel server.</div>';
        return;
    }

    const stat = deviceStat(s.settings.mode);
    list.innerHTML = s.devices.map(d => {
        const team = teamById(s, d.teamId);
        const ack = d.cardsVersion === s.cardsVersion
            ? '<span class="ack-ok">carte aggiornate ✓</span>'
            : '<span class="ack-old">carte da inviare</span>';
        return `
            <div class="list-item" data-id="${d.id}">
                <span class="dot ${d.connected ? 'on' : 'off'}"></span>
                <span class="swatch" style="background:${team?.color ?? '#555'}"></span>
                <div class="grow">
                    <div>${escapeHtml(d.name)} ${d.ready ? '<span class="pill pill-InGame">pronto</span>' : ''}</div>
                    <div class="device-meta">${escapeHtml(team?.name ?? '?')} · ${ack}${stat ? ` · ${stat.label.toLowerCase()} ${d[stat.key] ?? 0}` : ''}</div>
                </div>
                <button class="btn btn-ghost btn-small" data-action="fetch" ${d.connected ? '' : 'disabled'}>Preleva carte</button>
                <button class="btn btn-danger btn-small" data-action="kick">Espelli</button>
            </div>`;
    }).join('');

    for (const row of list.querySelectorAll('.list-item')) {
        const id = row.dataset.id;
        const name = s.devices.find(d => String(d.id) === id)?.name;
        row.querySelector('[data-action="kick"]').onclick = () =>
            confirm(`Espellere "${name}" dal server?`) && runAction(api.post(`/api/admin/devices/${id}/kick`));
        row.querySelector('[data-action="fetch"]').onclick = () => fetchCards(id);
    }
}

async function fetchCards(id) {
    toast('Richiesta inviata al telefono...', 'Info');
    const result = await runAction(api.post(`/api/admin/devices/${id}/fetch-cards`));
    if (result) document.dispatchEvent(new CustomEvent('calvarina:cards-changed'));
}
