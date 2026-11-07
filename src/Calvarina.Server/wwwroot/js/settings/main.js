// Impostazioni: cambio, eliminazione e richiesta della password (sempre con la password attuale)
// e, solo su Raspberry Pi, spegnimento del dispositivo del server.

import { api } from '../core/api.js';
import { requireAdmin, reloadOnUnauthorized } from '../core/auth-gate.js';
import { $, show } from '../core/dom.js';
import { runAction, toast } from '../core/toast.js';

await requireAdmin();
reloadOnUnauthorized();
await refresh();
await refreshPower();

$('form-change').addEventListener('submit', async (event) => {
    event.preventDefault();
    if ($('change-new').value !== $('change-confirm').value) {
        toast('Le due password nuove non coincidono.', 'Error');
        return;
    }
    const result = await runAction(api.post('/api/admin/password/change', {
        currentPassword: $('change-current').value,
        newPassword: $('change-new').value
    }));
    if (result) {
        event.target.reset();
        await refresh();
await refreshPower();
    }
});

$('form-require').addEventListener('submit', async (event) => {
    event.preventDefault();
    const result = await runAction(api.post('/api/admin/password/require', {
        currentPassword: $('require-current').value,
        requirePassword: $('require-password').checked
    }));
    $('require-current').value = '';
    if (result) await refresh();
await refreshPower();
});

$('form-delete').addEventListener('submit', async (event) => {
    event.preventDefault();
    if (!confirm('Eliminare la password?')) return;
    const result = await runAction(api.post('/api/admin/password/delete', { currentPassword: $('delete-current').value }));
    event.target.reset();
    if (result) await refresh();
await refreshPower();
});

$('form-power').addEventListener('submit', async (event) => {
    event.preventDefault();
    if (!confirm('Spegnere il Raspberry? Il server si fermerà per tutti.')) return;
    const result = await runAction(api.post('/api/admin/system/shutdown', { currentPassword: $('power-current').value }));
    event.target.reset();
    if (result) show($('power-off'), true);
});

/** Il riquadro di spegnimento compare solo se il server gira su un Raspberry Pi. */
async function refreshPower() {
    const system = await api.get('/api/admin/system');
    show($('card-power'), system.canShutdown);
    $('power-model').textContent = system.deviceModel ?? '';
    // Il Raspberry Pi 5 ha un tasto di accensione e da spento ha il LED rosso.
    if (/Raspberry Pi 5/i.test(system.deviceModel ?? '')) {
        $('power-restart-hint').textContent = 'Per riaccenderlo basta premere il suo tasto di accensione.';
        $('power-off-hint').textContent = 'Quando il LED diventa rosso fisso il Raspberry è spento: per riaccenderlo premi il tasto di accensione.';
    }
}

async function refresh() {
    const status = await api.get('/api/auth/status');
    $('password-status').textContent = !status.hasPassword
        ? 'Nessuna password impostata: dashboard e impostazioni sono aperte a tutti.'
        : status.requirePassword
            ? 'Password impostata e richiesta.'
            : 'Password impostata ma NON richiesta.';
    $('change-title').textContent = status.hasPassword ? 'Cambia password' : 'Imposta una password';
    show($('group-change-current'), status.hasPassword);
    show($('card-require'), status.hasPassword);
    show($('card-delete'), status.hasPassword);
    show($('group-power-current'), status.hasPassword);
    $('require-password').checked = status.requirePassword;
}
