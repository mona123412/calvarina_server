// Unisci i puntini: toccare i numeri in ordine crescente. Un errore fa ricominciare.

const SVG_NS = 'http://www.w3.org/2000/svg';

export function startDots(container, level, onComplete) {
    const count = Math.max(5, Math.min(level + 4, 24));

    const round = () => {
        container.innerHTML = `<h2>Tocca i puntini in ordine: 1 → ${count}</h2><svg viewBox="0 0 100 70"></svg><div class="feedback"></div>`;
        const svg = container.querySelector('svg');
        const points = placePoints(count);
        let next = 1;
        let last = null;

        points.forEach((p, index) => {
            const group = document.createElementNS(SVG_NS, 'g');
            group.style.cursor = 'pointer';
            group.innerHTML = `<circle cx="${p.x}" cy="${p.y}" r="4" fill="#f26946"></circle>
                <text x="${p.x}" y="${p.y + 1.3}" font-size="3.6" text-anchor="middle" fill="#fff" font-weight="700">${index + 1}</text>`;
            group.addEventListener('pointerdown', () => {
                if (index + 1 !== next) {
                    container.querySelector('.feedback').textContent = 'Ordine sbagliato! Si ricomincia...';
                    setTimeout(round, 900);
                    return;
                }
                group.querySelector('circle').setAttribute('fill', '#10b981');
                if (last) {
                    const line = document.createElementNS(SVG_NS, 'line');
                    Object.entries({ x1: last.x, y1: last.y, x2: p.x, y2: p.y, stroke: '#10b981', 'stroke-width': 0.8 })
                        .forEach(([k, v]) => line.setAttribute(k, v));
                    svg.insertBefore(line, svg.firstChild);
                }
                last = p;
                next++;
                if (next > count) {
                    container.innerHTML = '<h2>Corretto!</h2>';
                    onComplete();
                }
            });
            svg.appendChild(group);
        });
    };

    round();
}

function placePoints(count) {
    const points = [];
    let guard = 0;
    while (points.length < count && guard++ < 5000) {
        const p = { x: 6 + Math.random() * 88, y: 6 + Math.random() * 58 };
        if (points.every(q => Math.hypot(q.x - p.x, q.y - p.y) > 10)) points.push(p);
    }
    return points;
}
