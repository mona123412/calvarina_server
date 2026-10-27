// Bomba: innesco (lettore del server, telefoni o codice) e disinnesco (tasto o minigioco).

import { api } from '../core/api.js';
import { $, formatDuration, show } from '../core/dom.js';
import { runAction, toast } from '../core/toast.js';
import { startMinigame } from './minigames/index.js';

let settings;
let minigameStartedFor = null;
let holding = false;

export function initBomb(consoleState, realtime) {
    settings = consoleState.settings.bomb;

    $('bomb-arm-hint').textContent = !settings.useNfc
        ? 'Inserisci il codice segreto per innescare la bomba.'
        : consoleState.readerAvailable
            ? 'Appoggia la carta chiave al lettore NFC per innescare la bomba.'
            : 'Innesca la bomba avvicinando la carta chiave a un telefono della squadra attaccante.';
    show($('bomb-keypad'), !settings.useNfc);

    $('bomb-keypad').addEventListener('submit', async (event) => {
        event.preventDefault();
        await runAction(api.post('/api/console/bomb/arm', { code: $('bomb-code').value }));
        $('bomb-code').value = '';
    });

    const button = $('btn-defuse-hold');
    const press = (event) => {
        event.preventDefault();
        if (holding) return;
        holding = true;
        button.classList.add('holding');
        api.post('/api/console/bomb/hold-start').catch(err => toast(err.message, 'Error'));
    };
    const release = () => {
        if (!holding) return;
        holding = false;
        button.classList.remove('holding');
        api.post('/api/console/bomb/hold-stop').catch(() => { });
    };
    button.addEventListener('pointerdown', press);
    for (const type of ['pointerup', 'pointerleave', 'pointercancel']) button.addEventListener(type, release);
}

export function renderBomb(snapshot) {
    const bomb = snapshot.bomb;
    if (!bomb) return;
    const armed = bomb.status === 'Armed';
    show($('bomb-idle'), bomb.status === 'Idle');
    show($('bomb-armed'), armed);
    show($('bomb-final'), bomb.status === 'Defused' || bomb.status === 'Exploded');
    $('bomb-final').textContent = bomb.status === 'Defused' ? 'BOMBA DISINNESCATA' : bomb.status === 'Exploded' ? 'BOOM!' : '';

    const holdMethod = settings.defuseMethod === 'HoldButton';
    show($('bomb-hold-area'), armed && holdMethod);
    show($('bomb-minigame'), armed && !holdMethod);

    if (armed && !holdMethod && minigameStartedFor !== snapshot.gameId) {
        minigameStartedFor = snapshot.gameId;
        startMinigame($('bomb-minigame'), settings, () => runAction(api.post('/api/console/bomb/minigame-complete')));
    }
}

export function tickBomb(snapshot, serverNow) {
    const bomb = snapshot.bomb;
    if (bomb?.status !== 'Armed') return;
    $('bomb-timer').textContent = formatDuration((bomb.explodeAtMs ?? serverNow) - serverNow);

    const holdMs = settings.holdSeconds * 1000;
    const progress = bomb.defuseHoldSinceMs ? Math.min(1, (serverNow - bomb.defuseHoldSinceMs) / holdMs) : 0;
    $('defuse-progress').style.width = `${progress * 100}%`;
}
