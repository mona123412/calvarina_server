// Allarme "stile videogioco" (sirena) generato con Web Audio, senza file audio.

let context = null;

function audio() {
    context ??= new (window.AudioContext || window.webkitAudioContext)();
    if (context.state === 'suspended') context.resume();
    return context;
}

/** I browser bloccano i suoni finché la pagina non viene toccata: al primo tocco l'audio si sblocca. */
export function unlockAudio() {
    document.addEventListener('pointerdown', () => { try { audio(); } catch { } }, { once: true });
}

/** Sirena che sale e scende per qualche secondo. */
export function playAlarm(seconds = 4) {
    try {
        const ctx = audio();
        const start = ctx.currentTime;
        const osc = ctx.createOscillator();
        const gain = ctx.createGain();
        osc.type = 'sawtooth';
        for (let i = 0; i < seconds * 2; i++) {
            osc.frequency.setValueAtTime(620, start + i * 0.5);
            osc.frequency.linearRampToValueAtTime(1150, start + i * 0.5 + 0.45);
        }
        gain.gain.setValueAtTime(0.0001, start);
        gain.gain.exponentialRampToValueAtTime(0.3, start + 0.05);
        gain.gain.setValueAtTime(0.3, start + seconds - 0.1);
        gain.gain.exponentialRampToValueAtTime(0.0001, start + seconds);
        osc.connect(gain).connect(ctx.destination);
        osc.start(start);
        osc.stop(start + seconds);
    } catch {
        // un suono non deve mai bloccare la pagina
    }
}
