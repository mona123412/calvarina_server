// Grafici semplici disegnati su canvas (nessuna libreria esterna: il server può essere offline).

const PALETTE = ['#f26946', '#3b82f6', '#10b981', '#eab308', '#a855f7', '#ec4899', '#14b8a6', '#f97316'];
const TEXT = '#94a3b8';
const GRID = 'rgba(148,163,184,0.15)';

function setup(canvas) {
    const ratio = window.devicePixelRatio || 1;
    const width = canvas.clientWidth || 300;
    const height = Number(canvas.getAttribute('height')) || 220;
    canvas.width = width * ratio;
    canvas.height = height * ratio;
    canvas.style.height = height + 'px';
    const ctx = canvas.getContext('2d');
    ctx.scale(ratio, ratio);
    ctx.clearRect(0, 0, width, height);
    ctx.font = '11px Segoe UI, sans-serif';
    return { ctx, width, height };
}

function emptyMessage(ctx, width, height) {
    ctx.fillStyle = TEXT;
    ctx.textAlign = 'center';
    ctx.fillText('Nessun dato', width / 2, height / 2);
}

function axis(ctx, left, top, plotW, plotH, max) {
    ctx.strokeStyle = GRID;
    ctx.fillStyle = TEXT;
    ctx.textAlign = 'right';
    for (let i = 0; i <= 4; i++) {
        const y = top + plotH - (plotH * i) / 4;
        ctx.beginPath();
        ctx.moveTo(left, y);
        ctx.lineTo(left + plotW, y);
        ctx.stroke();
        ctx.fillText(String(Math.round((max * i) / 4 * 10) / 10), left - 4, y + 3);
    }
}

export function barChart(canvas, items) {
    const { ctx, width, height } = setup(canvas);
    if (items.length === 0) return emptyMessage(ctx, width, height);

    const left = 34, top = 10, bottom = 34;
    const plotW = width - left - 8, plotH = height - top - bottom;
    const max = Math.max(1, ...items.map(i => i.value));
    axis(ctx, left, top, plotW, plotH, max);

    const slot = plotW / items.length;
    const barW = Math.min(48, slot * 0.6);
    items.forEach((item, i) => {
        const h = (item.value / max) * plotH;
        const x = left + slot * i + (slot - barW) / 2;
        ctx.fillStyle = item.color || PALETTE[i % PALETTE.length];
        ctx.fillRect(x, top + plotH - h, barW, h);
        ctx.fillStyle = TEXT;
        ctx.textAlign = 'center';
        ctx.fillText(String(item.label).slice(0, 12), x + barW / 2, height - bottom + 14);
    });
}

export function lineChart(canvas, items) {
    const { ctx, width, height } = setup(canvas);
    if (items.length === 0) return emptyMessage(ctx, width, height);

    const left = 34, top = 10, bottom = 34;
    const plotW = width - left - 8, plotH = height - top - bottom;
    const max = Math.max(1, ...items.map(i => i.value));
    axis(ctx, left, top, plotW, plotH, max);

    const step = items.length > 1 ? plotW / (items.length - 1) : 0;
    ctx.strokeStyle = PALETTE[0];
    ctx.lineWidth = 2;
    ctx.beginPath();
    items.forEach((item, i) => {
        const x = left + step * i;
        const y = top + plotH - (item.value / max) * plotH;
        if (i === 0) ctx.moveTo(x, y); else ctx.lineTo(x, y);
    });
    ctx.stroke();

    ctx.fillStyle = TEXT;
    ctx.textAlign = 'center';
    items.forEach((item, i) => {
        if (i % 5 === 0 || i === items.length - 1) ctx.fillText(item.label, left + step * i, height - bottom + 14);
    });
}
