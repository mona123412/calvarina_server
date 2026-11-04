// Storico partite e statistiche dal database.

import { api } from '../core/api.js';
import { $, escapeHtml, formatDuration } from '../core/dom.js';
import { MODE_LABELS, REASON_LABELS, deviceStat, resultColumns } from '../core/labels.js';
import { runAction } from '../core/toast.js';
import { barChart, lineChart } from './charts.js';

export async function initHistory() {
    $('btn-refresh-history').onclick = refreshHistory;
    await refreshHistory();
}

export async function refreshHistory() {
    const [stats, history] = await Promise.all([api.get('/api/admin/stats'), api.get('/api/admin/history')]);
    renderKpis(stats);
    renderCharts(stats);
    renderTable(history);
}

function renderKpis(s) {
    const kpis = [
        ['Partite giocate', s.validGames],
        ['Interrotte', s.interruptedGames],
        ['Durata media', `${s.averageDurationMinutes} min`],
        ['Giocatori medi', s.averagePlayers]
    ];
    $('stats-kpis').innerHTML = kpis.map(([label, value]) =>
        `<div class="kpi"><div class="value">${escapeHtml(value)}</div><div class="label">${label}</div></div>`).join('');
}

function renderCharts(s) {
    barChart($('chart-wins'), s.winsByTeam.map(t => ({ label: t.teamName, value: t.wins, color: t.color })));
    barChart($('chart-modes'), s.gamesByMode.map(m => ({ label: MODE_LABELS[m.label] ?? m.label, value: m.value })));
    lineChart($('chart-days'), s.gamesPerDay.map(d => ({ label: d.label, value: d.value })));
    barChart($('chart-duration'), s.averageDurationByMode.map(m => ({ label: MODE_LABELS[m.label] ?? m.label, value: m.value })));
}

function renderTable(history) {
    const body = $('history-body');
    if (history.length === 0) {
        body.innerHTML = '<tr><td colspan="6" class="empty">Nessuna partita salvata.</td></tr>';
        return;
    }
    body.innerHTML = history.map(g => `
        <tr data-id="${g.id}">
            <td>${new Date(g.endedAtUtc).toLocaleString('it-IT')}</td>
            <td>${MODE_LABELS[g.mode] ?? g.mode}</td>
            <td>${formatDuration(g.durationSeconds * 1000)}</td>
            <td>${g.playerCount}</td>
            <td>${g.valid ? escapeHtml(g.summary) : `<span class="muted">${REASON_LABELS[g.reason] ?? 'Non valida'}</span>`}</td>
            <td class="row end">
                <button class="btn btn-ghost btn-small" data-action="view">Dettagli</button>
                <button class="btn btn-danger btn-small" data-action="delete">✕</button>
            </td>
        </tr>`).join('');

    for (const row of body.querySelectorAll('tr[data-id]')) {
        const id = row.dataset.id;
        row.querySelector('[data-action="view"]').onclick = () => showDetails(id);
        row.querySelector('[data-action="delete"]').onclick = async () => {
            if (!confirm('Eliminare questa partita dallo storico?')) return;
            await runAction(api.del(`/api/admin/history/${id}`));
            await refreshHistory();
        };
    }
}

async function showDetails(id) {
    const r = await api.get(`/api/admin/history/${id}`);
    // Solo i dati utili per la modalità giocata (es. niente morti in una partita a dominio).
    const columns = resultColumns(r.mode);
    const stat = deviceStat(r.mode);
    const teams = r.teams.map(t => `<tr><td><span class="swatch" style="background:${t.color}"></span> ${escapeHtml(t.name)}</td><td>${t.score}</td>${columns.map(c => `<td>${t[c.key]}</td>`).join('')}<td>${t.players}</td></tr>`).join('');
    const devices = r.devices.map(d => `<tr><td>${escapeHtml(d.name)}</td><td>${escapeHtml(r.teams.find(t => t.teamId === d.teamId)?.name ?? '')}</td>${stat ? `<td>${d[stat.key]}</td>` : ''}</tr>`).join('');

    const overlay = document.createElement('div');
    overlay.className = 'overlay';
    overlay.innerHTML = `
        <div class="modal wide">
            <h2>${MODE_LABELS[r.mode]} — ${escapeHtml(r.summary)}</h2>
            <p>${REASON_LABELS[r.reason] ?? r.reason} · durata ${formatDuration(r.durationSeconds * 1000)}</p>
            <table><thead><tr><th>Squadra</th><th>${escapeHtml(r.scoreLabel)}</th>${columns.map(c => `<th>${c.label}</th>`).join('')}<th>Giocatori</th></tr></thead><tbody>${teams}</tbody></table>
            <h3 style="margin-top:1rem">Dispositivi</h3>
            <table><thead><tr><th>Nome</th><th>Squadra</th>${stat ? `<th>${stat.label}</th>` : ''}</tr></thead><tbody>${devices}</tbody></table>
            <div class="row end" style="margin-top:1rem"><button class="btn btn-primary">Chiudi</button></div>
        </div>`;
    overlay.querySelector('button').onclick = () => overlay.remove();
    overlay.onclick = (e) => { if (e.target === overlay) overlay.remove(); };
    document.body.appendChild(overlay);
}
