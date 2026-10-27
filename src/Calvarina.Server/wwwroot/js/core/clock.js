// Sincronizzazione dell'orologio con il server (stile NTP).
// Ogni ping misura offset e ritardo; si tengono gli ultimi campioni e si usa la mediana
// degli offset dei campioni più veloci (quelli meno disturbati dal lag).

const BURST_PINGS = 8;
const BURST_INTERVAL_MS = 120;
const STEADY_INTERVAL_MS = 4000;
const MAX_SAMPLES = 16;
const BEST_SAMPLES = 5;

export class ClockSync {
    constructor() {
        this.samples = [];
        this.offset = 0;
        this.synced = false;
        this._timer = null;
    }

    start(realtime) {
        this.stop();
        let sent = 0;
        const ping = () => realtime.send('timePing', { t0: performance.now() });
        const burst = () => {
            ping();
            if (++sent < BURST_PINGS) this._timer = setTimeout(burst, BURST_INTERVAL_MS);
            else this._timer = setInterval(ping, STEADY_INTERVAL_MS);
        };
        burst();
    }

    stop() {
        clearTimeout(this._timer);
        clearInterval(this._timer);
        this._timer = null;
    }

    onPong({ t0, t1, t2 }, t3) {
        const rtt = (t3 - t0) - (t2 - t1);
        const offset = ((t1 - t0) + (t2 - t3)) / 2;
        this.samples.push({ rtt, offset });
        if (this.samples.length > MAX_SAMPLES) this.samples.shift();

        const best = [...this.samples].sort((a, b) => a.rtt - b.rtt).slice(0, BEST_SAMPLES).map(s => s.offset).sort((a, b) => a - b);
        this.offset = best[Math.floor(best.length / 2)];
        this.synced = true;
    }

    /** Ora attuale nell'orologio del server (ms). */
    serverNow() {
        return performance.now() + this.offset;
    }
}
