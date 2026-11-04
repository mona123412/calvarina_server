// Sparsa senza NFC: ogni pagina di gioco aperta custodisce una bandiera e ne mostra il codice.
// La pagina si riconosce con una chiave casuale salvata nella scheda: ricaricando resta la stessa
// bandiera, una nuova scheda ne crea un'altra.

import { api } from '../core/api.js';
import { $, escapeHtml, show, teamById } from '../core/dom.js';

const PAGE_KEY = 'calvarina-flag-page';
let flag = null;
let fetchedFor = null;

function pageKey() {
    const create = () => Array.from(crypto.getRandomValues(new Uint8Array(12)), b => b.toString(16).padStart(2, '0')).join('');
    try {
        let key = sessionStorage.getItem(PAGE_KEY);
        if (!key) {
            key = create();
            sessionStorage.setItem(PAGE_KEY, key);
        }
        return key;
    } catch {
        return (window.calvarinaPageKey ??= create());
    }
}

function usesConsoleFlags(snapshot) {
    const f = snapshot.settings.captureFlag;
    return snapshot.settings.mode === 'CaptureFlag' && !f.useNfc && f.flagType === 'Scattered';
}

export async function renderFlagBox(snapshot) {
    const box = $('flag-box');
    if (!usesConsoleFlags(snapshot)) {
        show(box, false);
        return;
    }
    show(box, true);

    // Si richiede di nuovo il codice quando cambia fase (alla ripartenza i codici cambiano) o la bandiera viene presa.
    const status = snapshot.flags?.flags.find(f => f.id === flag?.flagId);
    const key = JSON.stringify([snapshot.gameId, snapshot.phase, status?.locked ?? null]);
    if (key !== fetchedFor) {
        fetchedFor = key;
        try {
            flag = (await api.get(`/api/console/flag?page=${encodeURIComponent(pageKey())}`)).flag;
        } catch {
            fetchedFor = null;
        }
    }
    draw(snapshot);
}

function draw(snapshot) {
    $('flag-label').textContent = flag?.label ?? '—';
    $('flag-code').textContent = flag?.code ?? '----';
    $('flag-code').classList.toggle('taken', !!flag?.captured);
    const team = teamById(snapshot, flag?.capturedByTeamId);
    $('flag-status').innerHTML = flag?.captured
        ? `<span style="color:${team?.color ?? '#fff'}">Presa dalla squadra ${escapeHtml(team?.name ?? '?')}</span>`
        : 'Chi la trova inserisce questo codice sul proprio telefono';
}
