// Modulo "Modalità di gioco": legge/scrive le impostazioni e mostra solo le opzioni che hanno senso.

import { api } from '../core/api.js';
import { $, escapeHtml, show } from '../core/dom.js';
import { CHALLENGE_LABELS } from '../core/labels.js';
import { runAction } from '../core/toast.js';
import { store } from './store.js';

const checked = (id) => $(id).checked;
const check = (id, value) => { $(id).checked = !!value; };
const radio = (name) => document.querySelector(`input[name="${name}"]:checked`)?.value;
const setRadio = (name, value) => {
    const el = document.querySelector(`input[name="${name}"][value="${value}"]`);
    if (el) el.checked = true;
};
const num = (id) => Number($(id).value);

/** Coppia di spunte "propria squadra / squadre nemiche" (o attaccanti / difensori). */
const readVisibility = (ownId, enemiesId) => ({ own: checked(ownId), enemies: checked(enemiesId) });
const fillVisibility = (v, ownId, enemiesId) => { check(ownId, v?.own); check(enemiesId, v?.enemies); };

let teamsKey = '';

export async function initModeSettings() {
    const options = (methods) => methods.map(m => `<option value="${m}">${CHALLENGE_LABELS[m]}</option>`).join('');
    const all = Object.keys(CHALLENGE_LABELS);
    $('bomb-arm-method').innerHTML = options(all);
    $('bomb-defuse-method').innerHTML = options(all.filter(m => m !== 'None'));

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

function fillChallenge(prefix, c) {
    $(`${prefix}-method`).value = c.method;
    $(`${prefix}-hold`).value = c.holdSeconds;
    $(`${prefix}-level`).value = c.level;
    $(`${prefix}-custom-html`).value = c.customHtml;
    $(`${prefix}-custom-js`).value = c.customScript;
}

function readChallenge(prefix) {
    return {
        method: $(`${prefix}-method`).value,
        holdSeconds: num(`${prefix}-hold`),
        level: num(`${prefix}-level`),
        customHtml: $(`${prefix}-custom-html`).value,
        customScript: $(`${prefix}-custom-js`).value
    };
}

/** Mostra solo le opzioni della prova scelta (secondi, difficoltà o gioco personalizzato). */
function showChallenge(prefix) {
    const method = $(`${prefix}-method`).value;
    const group = $(`group-${prefix}`);
    show(group, method !== 'None');
    show(group.querySelector('[data-part="hold"]'), method === 'HoldButton');
    show(group.querySelector('[data-part="level"]'), !['None', 'HoldButton', 'Custom'].includes(method));
    show(group.querySelector('[data-part="custom"]'), method === 'Custom');
    return method;
}

function fillForm(s) {
    $('mode').value = s.mode;
    $('duration').value = s.durationMinutes;
    $('countdown').value = s.countdownSeconds;

    fillVisibility(s.deathmatch.deathsVisibility, 'dm-deaths-own', 'dm-deaths-enemies');

    const f = s.captureFlag;
    check('flag-use-nfc', f.useNfc);
    setRadio('flag-type', f.flagType);
    check('flag-stop', f.stopOnCapture);
    check('flag-reset', f.resetFlagsOnStop);
    check('flag-end-all', f.endWhenAllCaptured);
    $('flag-digits').value = String(f.codeDigits);
    fillVisibility(f.flagsVisibility, 'flag-vis-own', 'flag-vis-enemies');

    const d = s.domination;
    setRadio('dom-scoring', d.scoring);
    $('dom-step').value = d.exponentStepSeconds;
    check('dom-decay', d.decayEnabled);
    $('dom-decay-seconds').value = d.decaySeconds;
    check('dom-decay-console', d.decayTimerOnConsole);
    fillVisibility(d.pointsVisibility, 'dom-points-own', 'dom-points-enemies');
    fillVisibility(d.decayTimerVisibility, 'dom-timer-own', 'dom-timer-enemies');

    const b = s.bomb;
    $('bomb-attacker').value = String(b.attackerTeamId);
    check('bomb-use-nfc', b.useNfc);
    fillChallenge('bomb-arm', b.arm);
    check('bomb-end-on-arm', b.endOnArm);
    $('bomb-fuse').value = b.fuseSeconds;
    fillChallenge('bomb-defuse', b.defuse);
    check('bomb-timer-attackers', b.timerVisibility.attackers);
    check('bomb-timer-defenders', b.timerVisibility.defenders);
    check('bomb-alarm-devices', b.alarmOnDevices);
    check('bomb-alarm-console', b.alarmOnConsole);

    check('open-lobby', s.pageAccess.openFromLobby);
    check('open-dashboard', s.pageAccess.openFromDashboard);
    updateVisibility();
}

function readForm() {
    return {
        mode: $('mode').value,
        durationMinutes: num('duration'),
        countdownSeconds: num('countdown'),
        deathmatch: {
            deathsVisibility: readVisibility('dm-deaths-own', 'dm-deaths-enemies')
        },
        captureFlag: {
            useNfc: checked('flag-use-nfc'),
            flagType: radio('flag-type') ?? 'Static',
            stopOnCapture: checked('flag-stop'),
            resetFlagsOnStop: checked('flag-reset'),
            endWhenAllCaptured: checked('flag-end-all'),
            codeDigits: num('flag-digits'),
            flagsVisibility: readVisibility('flag-vis-own', 'flag-vis-enemies')
        },
        domination: {
            scoring: radio('dom-scoring') ?? 'Linear',
            exponentStepSeconds: num('dom-step'),
            decayEnabled: checked('dom-decay'),
            decaySeconds: num('dom-decay-seconds'),
            decayTimerOnConsole: checked('dom-decay-console'),
            pointsVisibility: readVisibility('dom-points-own', 'dom-points-enemies'),
            decayTimerVisibility: readVisibility('dom-timer-own', 'dom-timer-enemies')
        },
        bomb: {
            attackerTeamId: num('bomb-attacker'),
            useNfc: checked('bomb-use-nfc'),
            arm: readChallenge('bomb-arm'),
            endOnArm: checked('bomb-end-on-arm'),
            fuseSeconds: num('bomb-fuse'),
            defuse: readChallenge('bomb-defuse'),
            timerVisibility: { attackers: checked('bomb-timer-attackers'), defenders: checked('bomb-timer-defenders') },
            alarmOnDevices: checked('bomb-alarm-devices'),
            alarmOnConsole: checked('bomb-alarm-console')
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
    show($('opt-deathmatch'), mode === 'Deathmatch');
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
    $('flag-codes-hint').textContent = scattered
        ? 'Ogni pagina di gioco aperta mostra il codice di una bandiera: 3 pagine aperte = 3 bandiere. I giocatori inseriscono il codice sul telefono.'
        : 'Ogni telefono mostra il codice della bandiera che custodisce (2 telefoni = 2 bandiere per la squadra). Gli avversari inseriscono sul loro telefono il codice rubato.';
    show($('flag-nfc-hint'), nfc);

    // Dominio
    show($('group-dom-step'), radio('dom-scoring') === 'Exponential');
    const decay = checked('dom-decay');
    show($('group-dom-decay'), decay);
    for (const el of document.querySelectorAll('.vis-decay')) show(el, decay);

    // Bomba
    const arm = showChallenge('bomb-arm');
    show($('group-bomb-defend'), !checked('bomb-end-on-arm'));
    const defuse = showChallenge('bomb-defuse');
    show($('bomb-custom-help'), arm === 'Custom' || (defuse === 'Custom' && !checked('bomb-end-on-arm')));
}
