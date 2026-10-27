// Stato condiviso tra i moduli della dashboard. Chi vuole essere avvisato dei cambiamenti si iscrive.

const listeners = new Set();

export const store = {
    snapshot: null,
    settings: null,
    cards: [],
    reader: { available: false, name: null },

    subscribe(listener) {
        listeners.add(listener);
    },

    notify() {
        for (const listener of listeners) listener(this);
    },

    get teams() {
        return this.snapshot?.teams ?? [];
    },

    get gameActive() {
        return ['PreGame', 'Countdown', 'InGame'].includes(this.snapshot?.phase);
    }
};
