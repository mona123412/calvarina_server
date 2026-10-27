// "Bolla" admin: dashboard e impostazioni chiedono la password se la sessione non è valida.
// La sessione resta valida passando da una all'altra; la lobby la chiude.

import { api } from './api.js';

function buildGate() {
    const overlay = document.createElement('div');
    overlay.className = 'overlay';
    overlay.innerHTML = `
        <form class="modal" autocomplete="off">
            <h2>Area riservata</h2>
            <p>Inserisci la password dell'organizzatore per entrare.</p>
            <input type="password" name="password" placeholder="Password" autofocus />
            <div class="error"></div>
            <div class="row end" style="margin-top:0.8rem">
                <a class="btn btn-ghost" href="index.html">Torna alla lobby</a>
                <button class="btn btn-primary" type="submit">Entra</button>
            </div>
        </form>`;
    return overlay;
}

/** Risolve quando l'utente è autorizzato. */
export async function requireAdmin() {
    const status = await api.get('/api/auth/status');
    if (status.authorized) return;

    const overlay = buildGate();
    document.body.appendChild(overlay);
    const form = overlay.querySelector('form');
    const input = form.querySelector('input');
    const error = form.querySelector('.error');
    input.focus();

    await new Promise((resolve) => {
        form.addEventListener('submit', async (event) => {
            event.preventDefault();
            error.textContent = '';
            try {
                await api.post('/api/auth/login', { password: input.value });
                overlay.remove();
                resolve();
            } catch (err) {
                error.textContent = err.message;
                input.select();
            }
        });
    });
}

/** Se la sessione scade mentre si è dentro la bolla, si ricarica la pagina (che richiederà la password). */
export function reloadOnUnauthorized() {
    window.addEventListener('calvarina:unauthorized', () => location.reload());
}
