// Autorizzazione di questo browser come console (per aprire la pagina game dalla lobby).

import { api } from '../core/api.js';
import { $ } from '../core/dom.js';
import { runAction } from '../core/toast.js';

export async function initConsoleAccess() {
    $('btn-console-authorize').onclick = async () => {
        const label = prompt('Nome di questo dispositivo (es. Tablet base):', 'Console');
        if (label === null) return;
        await runAction(api.post('/api/admin/console/authorize', { label }));
        await refresh();
    };
    $('btn-console-revoke').onclick = async () => {
        if (!confirm('Revocare l\'autorizzazione a tutti i browser console?')) return;
        await runAction(api.post('/api/admin/console/revoke-all'));
        await refresh();
    };
    await refresh();
}

async function refresh() {
    const info = await api.get('/api/admin/console');
    const parts = [];
    if (info.isServerDevice) parts.push('Questo è il dispositivo del server: può sempre aprire la pagina di gioco dalla lobby.');
    else parts.push(info.thisBrowserAuthorized
        ? 'Questo browser è autorizzato come console di gioco.'
        : 'Questo browser NON è autorizzato: dalla lobby non aprirà la pagina di gioco.');
    parts.push(`Browser autorizzati: ${info.authorizedBrowsers}.`);
    $('console-status').textContent = parts.join(' ');
}
