// Carte accettate: aggiunta a mano o dal lettore del server, squadra di appartenenza, invio ai telefoni.

import { api } from '../core/api.js';
import { $, escapeHtml, show } from '../core/dom.js';
import { runAction, toast } from '../core/toast.js';
import { store } from './store.js';

let teamsKey = '';

export async function initCards() {
    $('card-add').addEventListener('submit', async (event) => {
        event.preventDefault();
        const result = await runAction(api.post('/api/admin/cards', {
            uid: $('card-uid').value,
            label: $('card-label').value,
            teamId: teamValue($('card-team').value)
        }));
        if (result) {
            $('card-uid').value = '';
            $('card-label').value = '';
            await loadCards();
        }
    });

    $('btn-read-card').onclick = readFromServerReader;
    $('btn-push-cards').onclick = () => runAction(api.post('/api/admin/cards/push'));
    $('btn-clear-cards').onclick = async () => {
        if (!confirm('Eliminare TUTTE le carte accettate?')) return;
        await runAction(api.post('/api/admin/cards/clear'));
        await loadCards();
    };
    document.addEventListener('calvarina:cards-changed', loadCards);

    let lastVersion = null;
    store.subscribe(() => {
        renderTeamSelect();
        if (store.snapshot.cardsVersion !== lastVersion) {
            lastVersion = store.snapshot.cardsVersion;
            loadCards();
        }
    });

    await loadReader();
    setInterval(loadReader, 5000);
}

async function loadCards() {
    const data = await api.get('/api/admin/cards');
    store.cards = data.cards;
    render();
}

async function loadReader() {
    try {
        store.reader = await api.get('/api/admin/reader');
    } catch {
        store.reader = { available: false };
    }
    show($('btn-read-card'), store.reader.available);
    $('reader-status').textContent = store.reader.available
        ? `Lettore del server: ${store.reader.name}`
        : 'Nessun lettore NFC collegato al server (si possono usare i telefoni o inserire a mano).';
}

async function readFromServerReader() {
    toast('Appoggia la carta al lettore del server...', 'Info');
    const button = $('btn-read-card');
    button.disabled = true;
    try {
        const result = await api.post('/api/admin/reader/read');
        $('card-uid').value = result.uid;
        $('card-label').focus();
        toast('Carta letta: ' + result.uid, 'Success');
    } catch (err) {
        toast(err.message, 'Warning');
    } finally {
        button.disabled = false;
    }
}

function teamOptions(selected) {
    const options = [`<option value="">Neutra (nessuna squadra)</option>`]
        .concat(store.teams.map(t => `<option value="${t.id}" ${t.id === selected ? 'selected' : ''}>${escapeHtml(t.name)}</option>`));
    return options.join('');
}

function renderTeamSelect() {
    const key = JSON.stringify(store.teams);
    if (key === teamsKey) return;
    teamsKey = key;
    const current = $('card-team').value;
    $('card-team').innerHTML = teamOptions(null);
    $('card-team').value = current;
    render();
}

function render() {
    const list = $('cards-list');
    if (store.cards.length === 0) {
        list.innerHTML = '<div class="empty">Nessuna carta registrata.</div>';
        return;
    }
    list.innerHTML = store.cards.map(c => {
        const team = store.teams.find(t => t.id === c.teamId);
        return `
            <div class="list-item" data-uid="${escapeHtml(c.uid)}">
                <span class="swatch" style="background:${team?.color ?? '#94a3b8'}"></span>
                <div class="grow">
                    <div>${escapeHtml(c.label || '(senza nome)')}</div>
                    <div class="device-meta mono">${escapeHtml(c.uid)}</div>
                </div>
                <select class="btn-small" style="width:auto">${teamOptions(c.teamId)}</select>
                <button class="btn btn-danger btn-small" data-action="delete">✕</button>
            </div>`;
    }).join('');

    for (const row of list.querySelectorAll('.list-item')) {
        const uid = row.dataset.uid;
        const card = store.cards.find(c => c.uid === uid);
        row.querySelector('select').onchange = (e) =>
            runAction(api.post('/api/admin/cards', { uid, label: card.label, teamId: teamValue(e.target.value) }));
        row.querySelector('[data-action="delete"]').onclick = async () => {
            if (!confirm('Eliminare questa carta?')) return;
            await runAction(api.del(`/api/admin/cards/${encodeURIComponent(uid)}`));
            await loadCards();
        };
    }
}

function teamValue(value) {
    return value === '' ? null : Number(value);
}
