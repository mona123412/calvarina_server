// Memoria: compare una sequenza per qualche secondo, poi va riscritta identica.

export function startMemory(container, alphabet, level, onComplete) {
    const length = Math.max(3, level);

    const round = () => {
        const sequence = Array.from({ length }, () => alphabet[Math.floor(Math.random() * alphabet.length)]).join('');
        container.innerHTML = `
            <h2>Memorizza la sequenza</h2>
            <div class="sequence">${sequence}</div>
            <div class="muted">Sparisce tra poco...</div>`;

        setTimeout(() => {
            container.innerHTML = `
                <h2>Scrivi la sequenza</h2>
                <form autocomplete="off">
                    <input type="text" maxlength="${length}" autofocus />
                    <button class="btn btn-success" type="submit">Conferma</button>
                </form>
                <div class="feedback"></div>`;
            const input = container.querySelector('input');
            input.focus();
            container.querySelector('form').addEventListener('submit', (event) => {
                event.preventDefault();
                if (input.value.trim().toUpperCase() === sequence) {
                    container.innerHTML = '<h2>Corretto!</h2>';
                    onComplete();
                } else {
                    container.querySelector('.feedback').textContent = 'Sbagliato! Nuova sequenza...';
                    setTimeout(round, 1200);
                }
            });
        }, 1500 + length * 450);
    };

    round();
}
