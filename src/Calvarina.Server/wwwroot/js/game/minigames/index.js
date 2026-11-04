// Scelta del minigioco (innesco o disinnesco della bomba) in base alla prova configurata.

import { startMemory } from './memory.js';
import { startMath } from './math.js';
import { startDots } from './dots.js';
import { startCustom } from './custom.js';

const ALPHABETS = {
    MemoryNumbers: '0123456789',
    MemoryLetters: 'ABCDEFGHJKLMNPQRSTUVWXYZ',
    MemoryMixed: 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789'
};

/** Avvia il minigioco nel contenitore; onComplete viene chiamato una sola volta a gioco risolto. */
export function startMinigame(container, challenge, onComplete) {
    let done = false;
    const complete = () => {
        if (done) return;
        done = true;
        onComplete();
    };

    const level = challenge.level;
    switch (challenge.method) {
        case 'MemoryNumbers':
        case 'MemoryLetters':
        case 'MemoryMixed':
            return startMemory(container, ALPHABETS[challenge.method], level, complete);
        case 'Math':
            return startMath(container, level, complete);
        case 'ConnectDots':
            return startDots(container, level, complete);
        case 'Custom':
            return startCustom(container, challenge.customHtml, challenge.customScript, complete);
    }
}
