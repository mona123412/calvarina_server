// Gioco personalizzato: HTML e JavaScript scritti dall'organizzatore, eseguiti in un riquadro isolato
// (sandbox senza accesso alla pagina, ai cookie o al server).
//
// Regole:
//  - il JavaScript deve definire   function calvarinaAvvia(contenitore) { ... }
//  - quando il gioco è risolto deve chiamare   calvarinaCompletato()

export function startCustom(container, html, script, onComplete) {
    if (!script?.trim()) {
        container.innerHTML = '<h2>Gioco personalizzato non configurato</h2><p class="muted">Inserisci HTML e JavaScript nella dashboard.</p>';
        return;
    }

    const bridge = `
        window.calvarinaCompletato = function () { parent.postMessage({ calvarina: 'completato' }, '*'); };
        window.addEventListener('load', function () {
            try {
                if (typeof calvarinaAvvia !== 'function') throw new Error('Manca la funzione calvarinaAvvia(contenitore)');
                calvarinaAvvia(document.getElementById('calvarina-gioco'));
            } catch (e) {
                document.body.insertAdjacentHTML('beforeend', '<pre style="color:red">' + e.message + '</pre>');
            }
        });`;

    const frame = document.createElement('iframe');
    frame.setAttribute('sandbox', 'allow-scripts');
    frame.srcdoc = `<!DOCTYPE html><html><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"></head>
        <body><div id="calvarina-gioco">${html ?? ''}</div>
        <script>${bridge}<\/script>
        <script>${script.replaceAll('</script', '<\\/script')}<\/script></body></html>`;

    window.addEventListener('message', function listener(event) {
        if (event.source !== frame.contentWindow || event.data?.calvarina !== 'completato') return;
        window.removeEventListener('message', listener);
        onComplete();
    });

    container.innerHTML = '';
    container.appendChild(frame);
}
