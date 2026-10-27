// Calcoli facili: una serie di operazioni da risolvere di fila. Un errore fa ricominciare.

export function startMath(container, level, onComplete) {
    const total = Math.max(3, Math.min(level, 15));
    let solved = 0;

    const question = () => {
        const max = 10 + level * 3;
        const a = 1 + Math.floor(Math.random() * max);
        const b = 1 + Math.floor(Math.random() * max);
        const ops = [
            { text: `${a} + ${b}`, value: a + b },
            { text: `${Math.max(a, b)} − ${Math.min(a, b)}`, value: Math.abs(a - b) },
            { text: `${a % 10 + 1} × ${b % 10 + 1}`, value: (a % 10 + 1) * (b % 10 + 1) }
        ];
        return ops[Math.floor(Math.random() * ops.length)];
    };

    const next = (feedback = '') => {
        const q = question();
        container.innerHTML = `
            <h2>Risolvi (${solved + 1}/${total})</h2>
            <div class="question">${q.text} = ?</div>
            <form autocomplete="off">
                <input type="text" inputmode="numeric" autofocus />
                <button class="btn btn-success" type="submit">Conferma</button>
            </form>
            <div class="feedback">${feedback}</div>`;
        const input = container.querySelector('input');
        input.focus();
        container.querySelector('form').addEventListener('submit', (event) => {
            event.preventDefault();
            if (Number(input.value) === q.value) {
                solved++;
                if (solved >= total) {
                    container.innerHTML = '<h2>Corretto!</h2>';
                    onComplete();
                } else {
                    next();
                }
            } else {
                solved = 0;
                next('Sbagliato! Si ricomincia da capo.');
            }
        });
    };

    next();
}
