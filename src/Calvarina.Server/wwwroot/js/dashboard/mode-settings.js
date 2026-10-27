// Modulo "Modalità di gioco": legge/scrive le impostazioni e mostra solo le opzioni che hanno senso.

import { api } from '../core/api.js';
import { $, escapeHtml, show } from '../core/dom.js';
import { DEFUSE_LABELS } from '../core/labels.js';
import { runAction } from '../core/toast.js';
import { store } from './store.js';

const checked = (id) => $(id).checked;
const radio = (name) => document.querySelector(`input[name="${name}"]:checked`)?.value;
const setRadio = (name, value) => {
    const el = document.querySelector(`input[name="${name}"][value="${value}"]`);
    if (el) el.checked = true;
};
const num = (id) => Number($(id).value);

let teamsKey = '';

export async function initModeSettings() {
    $('bomb-defuse').innerHTML = Object.entries(DEFUSE_LABELS)
        .map(([value, label]) => `<option value="${value}">${label}</option>`).join('');

    store.settings = await api.get('/api/admin/settings');
    fillForm(store.settings);

    const form = $('mode-form');
    form.addEventListener('input', updateVisibility);
    form.addEventListener('change', updateVisibility);
    form.addEventListener('submit', async (event) => {
        event.preventDefault();
        const result = await runAction(api.put('/api/admin/settings', readForm()));
        if (result) {
            store.settings = await api.get('/api/admin/settings');
            fillForm(store.settings);
        }
    });

    store.subscribe(onStoreChanged);
}

function onStoreChanged() {
    const key = JSON.stringify(store.teams);
    if (key !== teamsKey) {
        teamsKey = key;
        const current = $('bomb-attacker').value || String(store.settings.bomb.attackerTeamId);
        $('bomb-attacker').innerHTML = store.teams.map(t => `<option value="${t.id}">${escapeHtml(t.name)}</option>`).join('');
        $('bomb-attacker').value = store.teams.some(t => String(t.id) === current) ? current : String(store.teams[0]?.id ?? '');
    }

    // A partita avviata le impostazioni non si possono cambiare.
    const locked = store.gameActive;
    for (const el of $('mode-form').elements) el.disabled = locked;
    $('btn-save-settings').textContent = locked ? 'Partita in corso: impostazioni bloccate' : 'Salva modalità';
    if (!locked) updateVisibility();
}

function fillForm(s) {
    $('mode').value = s.mode;
    $('duration').value = s.durationMinutes;
    $('countdown').value = s.countdownSeconds;

    const f = s.captureFlag;
    $('flag-use-nfc').checked = f.useNfc;
    setRadio('flag-type', f.flagType);
    $('flag-stop').checked = f.stopOnCapture;
    $('flag-reset').checked = f.resetFlagsOnStop;
    $('flag-end-all').checked = f.endWhenAllCaptured;
    $('flag-count').value = f.codeFlagCount;
    $('flag-digits').value = String(f.codeDigits);

    setRadio('dom-scoring', s.domination.scoring);
    $('dom-step').value = s.domination.exponentStepSeconds;

    const b = s.bomb;
    $('bomb-attacker').value = String(b.attackerTeamId);
    $('bomb-use-nfc').checked = b.useNfc;
    $('bomb-end-on-arm').checked = b.endOnArm;
    $('bomb-fuse').value = b.fuseSeconds;
    $('bomb-defuse').value = b.defuseMethod;
    $('bomb-show-timer').checked = b.showTimerOnDevices;
    $('bomb-hold').value = b.holdSeconds;
    $('bomb-level').value = b.minigameLevel;
    $('bomb-custom-html').value = b.customHtml;
    $('bomb-custom-js').value = b.customScript;

    $('open-lobby').checked = s.pageAccess.openFromLobby;
    $('open-dashboard').checked = s.pageAccess.openFromDashboard;
    updateVisibility();
}

function readForm() {
    return {
        mode: $('mode').value,
        durationMinutes: num('duration'),
        countdownSeconds: num('countdown'),
        captureFlag: {
            useNfc: checked('flag-use-nfc'),
            flagType: radio('flag-type') ?? 'Static',
            stopOnCapture: checked('flag-stop'),
            resetFlagsOnStop: checked('flag-reset'),
            endWhenAllCaptured: checked('flag-end-all'),
            codeFlagCount: num('flag-count'),
            codeDigits: num('flag-digits')
        },
        domination: {
            scoring: radio('dom-scoring') ?? 'Linear',
            exponentStepSeconds: num('dom-step')
        },
        bomb: {
            attackerTeamId: num('bomb-attacker'),
            useNfc: checked('bomb-use-nfc'),
            endOnArm: checked('bomb-end-on-arm'),
            fuseSeconds: num('bomb-fuse'),
            defuseMethod: $('bomb-defuse').value,
            showTimerOnDevices: checked('bomb-show-timer'),
            holdSeconds: num('bomb-hold'),
            minigameLevel: num('bomb-level'),
            customHtml: $('bomb-custom-html').value,
            customScript: $('bomb-custom-js').value
        },
        pageAccess: {
            openFromLobby: checked('open-lobby'),
            openFromDashboard: checked('open-dashboard')
        }
    };
}

/** Mostra/nasconde le opzioni in base alle scelte, come richiesto dalle regole di ogni modalità. */
function updateVisibility() {
    const mode = $('mode').value;
    show($('opt-flag'), mode === 'CaptureFlag');
    show($('opt-domination'), mode === 'Domination');
    show($('opt-bomb'), mode === 'Bomb');

    // Cattura bandiera
    const nfc = checked('flag-use-nfc');
    $('flag-type-dynamic').disabled = !nfc;
    $('row-flag-dynamic').style.opacity = nfc ? 1 : 0.45;
    if (!nfc && radio('flag-type') === 'Dynamic') setRadio('flag-type', 'Static');

    const type = radio('flag-type') ?? 'Static';
    const scattered = type === 'Scattered';
    const stop = scattered && checked('flag-stop');
    show($('row-flag-stop'), scattered);
    show($('row-flag-reset'), stop);
    show($('row-flag-end-all'), type === 'Static' || (scattered && !stop));
    $('flag-end-all-label').textContent = type === 'Static'
        ? 'Termina quando tutte le bandiere sono state rubate'
        : 'Termina quando tutte le bandiere sono state prese';
    show($('row-flag-codes'), !nfc);
    show($('group-flag-count'), !nfc && scattered);
    show($('flag-nfc-hint'), nfc);

    // Dominio
    show($('group-dom-step'), radio('dom-scoring') === 'Exponential');

    // Bomba
    show($('group-bomb-defend'), !checked('bomb-end-on-arm'));
    const defuse = $('bomb-defuse').value;
    show($('group-bomb-hold'), defuse === 'HoldButton');
    show($('group-bomb-level'), !['HoldButton', 'Custom'].includes(defuse));
    show($('group-bomb-custom'), defuse === 'Custom');
}
