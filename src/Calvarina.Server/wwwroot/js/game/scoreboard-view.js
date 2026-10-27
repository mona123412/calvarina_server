// Tabellone per deathmatch e cattura bandiera.

import { $, escapeHtml } from '../core/dom.js';

export function renderScoreboard(snapshot) {
    const flags = snapshot.flags;
    const teams = snapshot.teams.filter(t => snapshot.devices.some(d => d.teamId === t.id) || flags?.scores?.[t.id] !== undefined);

    $('scoreboard').innerHTML = teams.map(team => {
        const devices = snapshot.devices.filter(d => d.teamId === team.id);
        const value = flags ? (flags.scores[team.id] ?? 0) : devices.reduce((sum, d) => sum + d.deaths, 0);
        const label = flags ? 'bandiere' : 'morti';
        return `
            <div class="score-card" style="--team-color:${team.color}">
                <h3>${escapeHtml(team.name)}</h3>
                <div class="value">${value}</div>
                <div class="label">${label}</div>
            </div>`;
    }).join('');
}
