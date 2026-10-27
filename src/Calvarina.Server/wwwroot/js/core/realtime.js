// Connessione WebSocket al server con riconnessione automatica e orologio sincronizzato.

import { ClockSync } from './clock.js';

export class Realtime {
    constructor(page) {
        this.page = page;
        this.clock = new ClockSync();
        this.handlers = new Map();
        this.ws = null;
        this.connected = false;
        this.retry = 0;
    }

    on(type, handler) {
        if (!this.handlers.has(type)) this.handlers.set(type, []);
        this.handlers.get(type).push(handler);
        return this;
    }

    connect() {
        const protocol = location.protocol === 'https:' ? 'wss' : 'ws';
        const ws = new WebSocket(`${protocol}://${location.host}/ws`);
        this.ws = ws;

        ws.onopen = () => {
            this.retry = 0;
            this.connected = true;
            this.send('hello', { role: 'Web', page: this.page });
            this.clock.start(this);
            this.emit('open');
        };
        ws.onmessage = (event) => {
            const receivedAt = performance.now();
            const message = JSON.parse(event.data);
            if (message.type === 'timePong') {
                this.clock.onPong(message.data, receivedAt);
                return;
            }
            this.emit(message.type, message.data);
        };
        ws.onclose = () => {
            this.connected = false;
            this.clock.stop();
            this.emit('close');
            const delay = Math.min(5000, 400 * 2 ** this.retry++);
            setTimeout(() => this.connect(), delay);
        };
        return this;
    }

    send(type, data) {
        if (this.ws?.readyState === WebSocket.OPEN) this.ws.send(JSON.stringify({ type, data }));
    }

    emit(type, data) {
        for (const handler of this.handlers.get(type) ?? []) handler(data);
    }

    serverNow() {
        return this.clock.serverNow();
    }
}

/** Mostra una striscia rossa in alto quando la connessione cade. */
export function bindConnectionBanner(realtime) {
    const banner = document.createElement('div');
    banner.className = 'connection-banner hidden';
    banner.textContent = 'Connessione al server persa: riconnessione in corso...';
    document.body.appendChild(banner);
    realtime.on('open', () => banner.classList.add('hidden'));
    realtime.on('close', () => banner.classList.remove('hidden'));
}
