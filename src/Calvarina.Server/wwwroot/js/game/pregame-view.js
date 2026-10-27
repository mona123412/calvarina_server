// Pre-game: chi è pronto in ogni squadra.

import { $, escapeHtml } from '../core/dom.js';

export function renderPreGame(snapshot) {
    const checkIn = snapshot.teamCheckInRequired;
    $('pregame-teams').innerHTML = snapshot.teams
        .map(team => ({ team, devices: snapshot.devices.filter(d => d.teamId === team.id && d.connected) }))
        .filter(x => x.devices.length > 0)
        .map(({ team, devices }) => `
            <div class="ready-team" style="--team-color:${team.color}">
                <h3>${escapeHtml(team.name)}</h3>
                ${checkIn ? `<div class="line"><span>Carta squadra</span><span class="${snapshot.checkedInTeamIds.includes(team.id) ? 'ok' : ''}">${snapshot.checkedInTeamIds.includes(team.id) ? 'verificata' : 'da scansionare'}</span></div>` : ''}
                ${devices.map(d => `<div class="line"><span>${escapeHtml(d.name)}</span><span class="${d.ready ? 'ok' : ''}">${d.ready ? 'PRONTO' : 'in attesa'}</span></div>`).join('')}
            </div>`).join('');
}
