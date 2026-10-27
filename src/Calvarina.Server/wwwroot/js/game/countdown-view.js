// Conto alla rovescia sincronizzato con l'orologio del server.

import { $ } from '../core/dom.js';

export function renderCountdown(snapshot, serverNow) {
    const remaining = (snapshot.timing.startAtMs ?? serverNow) - serverNow;
    $('countdown-number').textContent = String(Math.max(0, Math.ceil(remaining / 1000)));
}
