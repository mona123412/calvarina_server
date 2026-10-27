// Impostazioni: cambio, eliminazione e richiesta della password (sempre con la password attuale).

import { api } from '../core/api.js';
import { requireAdmin, reloadOnUnauthorized } from '../core/auth-gate.js';
import { $, show } from '../core/dom.js';
import { runAction, toast } from '../core/toast.js';

await requireAdmin();
reloadOnUnauthorized();
await refresh();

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
});

$('form-delete').addEventListener('submit', async (event) => {
    event.preventDefault();
    if (!confirm('Eliminare la password?')) return;
    const result = await runAction(api.post('/api/admin/password/delete', { currentPassword: $('delete-current').value }));
    event.target.reset();
    if (result) await refresh();
});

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
    $('require-password').checked = status.requirePassword;
}
