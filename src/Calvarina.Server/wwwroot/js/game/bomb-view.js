// Bomba: innesco (lettore del server, telefoni o codice) con eventuale prova, e disinnesco
// (tasto da tenere premuto o minigioco). Le prove usano le stesse azioni del server.

import { api } from '../core/api.js';
import { $, formatDuration, show } from '../core/dom.js';
import { runAction, toast } from '../core/toast.js';
import { startMinigame } from './minigames/index.js';

let settings;
let minigameKey = null;
let holding = false;

export function initBomb(consoleState) {
    settings = consoleState.settings.bomb;

    $('bomb-arm-hint').textContent = !settings.useNfc
        ? 'Inserisci il codice di innesco (compare sui telefoni della squadra attaccante).'
        : consoleState.readerAvailable
            ? 'Appoggia la carta chiave al lettore NFC per innescare la bomba.'
            : 'Innesca la bomba avvicinando la carta chiave a un telefono della squadra attaccante.';
    show($('bomb-keypad'), !settings.useNfc);

    $('bomb-keypad').addEventListener('submit', async (event) => {
        event.preventDefault();
        await runAction(api.post('/api/console/bomb/arm', { code: $('bomb-code').value }));
        $('bomb-code').value = '';
    });

    const button = $('btn-bomb-hold');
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

/** Prova in corso: innesco (dopo carta/codice) o disinnesco (bomba innescata). */
function activeChallenge(bomb) {
    if (bomb.status === 'Arming') return settings.arm;
    if (bomb.status === 'Armed') return settings.defuse;
    return null;
}

export function renderBomb(snapshot) {
    const bomb = snapshot.bomb;
    if (!bomb) return;
    const arming = bomb.status === 'Arming';
    const challenge = activeChallenge(bomb);

    show($('bomb-idle'), bomb.status === 'Idle');
    show($('bomb-timer'), bomb.status === 'Armed');
    show($('bomb-challenge'), challenge != null);
    show($('bomb-final'), bomb.status === 'Defused' || bomb.status === 'Exploded');
    $('bomb-final').textContent = bomb.status === 'Defused' ? 'BOMBA DISINNESCATA' : bomb.status === 'Exploded' ? 'BOOM!' : '';

    if (!challenge) return;
    $('bomb-challenge').classList.toggle('bomb-challenge-arming', arming);
    $('bomb-challenge-title').textContent = arming ? 'Completa la prova per innescare la bomba' : 'Disinnesca la bomba!';
    $('btn-bomb-hold').innerHTML = arming ? 'TIENI PREMUTO<br />PER INNESCARE' : 'TIENI PREMUTO<br />PER DISINNESCARE';

    const hold = challenge.method === 'HoldButton';
    show($('bomb-hold-area'), hold);
    show($('bomb-minigame'), !hold);

    const key = `${snapshot.gameId}:${bomb.status}`;
    if (!hold && minigameKey !== key) {
        minigameKey = key;
        startMinigame($('bomb-minigame'), challenge, () => runAction(api.post('/api/console/bomb/minigame-complete')));
    }
}

export function tickBomb(snapshot, serverNow) {
    const bomb = snapshot.bomb;
    if (!bomb) return;
    if (bomb.status === 'Armed') $('bomb-timer').textContent = formatDuration((bomb.explodeAtMs ?? serverNow) - serverNow);

    const challenge = activeChallenge(bomb);
    if (challenge?.method !== 'HoldButton') return;
    const holdMs = challenge.holdSeconds * 1000;
    const progress = bomb.holdSinceMs ? Math.min(1, (serverNow - bomb.holdSinceMs) / holdMs) : 0;
    $('bomb-hold-progress').style.width = `${progress * 100}%`;
}
