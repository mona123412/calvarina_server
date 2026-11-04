// Testi in italiano per i valori che arrivano dal server.

export const MODE_LABELS = {
    Deathmatch: 'Deathmatch',
    CaptureFlag: 'Cattura bandiera',
    Domination: 'Dominio',
    Bomb: 'Bomba'
};

export const PHASE_LABELS = {
    Lobby: 'In attesa',
    PreGame: 'Preparazione',
    Countdown: 'Conto alla rovescia',
    InGame: 'In gioco',
    Results: 'Risultati'
};

export const FLAG_TYPE_LABELS = {
    Static: 'Statica',
    Dynamic: 'Dinamica',
    Scattered: 'Sparsa'
};

/** Prove della bomba sulla pagina game (innesco e disinnesco). */
export const CHALLENGE_LABELS = {
    None: 'Nessuna prova',
    HoldButton: 'Tasto da tenere premuto',
    MemoryNumbers: 'Memoria: numeri',
    MemoryLetters: 'Memoria: lettere',
    MemoryMixed: 'Memoria: numeri e lettere',
    Math: 'Calcoli facili',
    ConnectDots: 'Unisci i puntini',
    Custom: 'Gioco personalizzato'
};

export const REASON_LABELS = {
    TimeUp: 'Tempo scaduto',
    AdminEnded: 'Terminata dall\'organizzatore',
    EmergencyStop: 'Arresto di emergenza',
    AllFlagsCaptured: 'Bandiere finite',
    BombArmed: 'Bomba innescata',
    BombExploded: 'Bomba esplosa',
    BombDefused: 'Bomba disinnescata'
};

/** Descrizione breve delle impostazioni di una partita. */
export function describeSettings(s) {
    if (!s) return [];
    const lines = [`Durata: ${s.durationMinutes} min`];
    if (s.mode === 'CaptureFlag') {
        const f = s.captureFlag;
        lines.push(`Bandiere: ${FLAG_TYPE_LABELS[f.flagType]} ${f.useNfc ? '(carte NFC)' : '(codici)'}`);
        if (f.flagType === 'Scattered' && f.stopOnCapture) lines.push(f.resetFlagsOnStop ? 'Stop a ogni cattura, bandiere riutilizzabili' : 'Stop a ogni cattura');
        if (f.endWhenAllCaptured) lines.push('Fine quando le bandiere sono finite');
    } else if (s.mode === 'Domination') {
        const d = s.domination;
        lines.push(d.scoring === 'Exponential' ? `Punteggio esponenziale (x+1 ogni ${d.exponentStepSeconds}s)` : 'Punteggio lineare (1 punto/s)');
        if (d.decayEnabled) lines.push(`Il punto torna libero ${d.decaySeconds}s dopo l'ultimo clic`);
    } else if (s.mode === 'Bomb') {
        const b = s.bomb;
        if (b.arm.method !== 'None') lines.push(`Innesco: ${CHALLENGE_LABELS[b.arm.method]}`);
        lines.push(b.endOnArm ? 'Fine partita all\'innesco' : `Esplosione dopo ${b.fuseSeconds}s, disinnesco: ${CHALLENGE_LABELS[b.defuse.method]}`);
    }
    return lines;
}

/** Colonne dei risultati utili per la modalità, oltre al punteggio (nel deathmatch il punteggio sono le morti). */
export function resultColumns(mode) {
    return mode === 'CaptureFlag' ? [{ key: 'captures', label: 'Catture' }] : [];
}

/** Dato personale di ogni dispositivo utile per la modalità (null = nessuno). */
export function deviceStat(mode) {
    if (mode === 'Deathmatch') return { key: 'deaths', label: 'Morti' };
    if (mode === 'CaptureFlag') return { key: 'captures', label: 'Catture' };
    return null;
}
