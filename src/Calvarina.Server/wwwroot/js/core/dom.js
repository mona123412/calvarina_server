// Piccoli aiuti per il DOM, condivisi da tutte le pagine.

export const $ = (id) => document.getElementById(id);

export function escapeHtml(value) {
    return String(value ?? '')
        .replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;')
        .replaceAll('"', '&quot;').replaceAll("'", '&#39;');
}

/** Formatta millisecondi come mm:ss (o h:mm:ss). */
export function formatDuration(ms) {
    const total = Math.max(0, Math.ceil(ms / 1000));
    const h = Math.floor(total / 3600);
    const m = Math.floor((total % 3600) / 60);
    const s = total % 60;
    const mm = String(m).padStart(2, '0');
    const ss = String(s).padStart(2, '0');
    return h > 0 ? `${h}:${mm}:${ss}` : `${mm}:${ss}`;
}

export function show(element, visible) {
    element.classList.toggle('hidden', !visible);
}

export function teamById(snapshot, id) {
    return snapshot?.teams?.find(t => t.id === id);
}
