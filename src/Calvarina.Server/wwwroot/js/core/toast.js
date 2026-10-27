// Notifiche a comparsa in basso a destra.

import { escapeHtml } from './dom.js';

function host() {
    let el = document.getElementById('toast-host');
    if (!el) {
        el = document.createElement('div');
        el.id = 'toast-host';
        document.body.appendChild(el);
    }
    return el;
}

/** level: Info | Success | Warning | Error */
export function toast(text, level = 'Info', durationMs = 3500) {
    if (!text) return;
    const el = document.createElement('div');
    el.className = `toast ${level}`;
    el.innerHTML = escapeHtml(text);
    host().appendChild(el);
    setTimeout(() => el.remove(), durationMs);
}

/** Esegue un'azione e mostra il messaggio (o l'errore) restituito dal server. */
export async function runAction(promise, successText) {
    try {
        const result = await promise;
        toast(result?.message || successText || 'Fatto.', 'Success');
        return result;
    } catch (err) {
        toast(err.message, 'Error', 5000);
        return null;
    }
}
