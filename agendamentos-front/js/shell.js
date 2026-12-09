import { CONFIG } from './config.js';

const icon = (d) => `<svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="${d}"/></svg>`;
const links = [
  ['agenda.html', 'Agenda', 'M3 5h18v16H3zM3 10h18M8 3v4M16 3v4'],
  ['prestadores.html', 'Prestadores', 'M12 12a4 4 0 100-8 4 4 0 000 8zM4 21c0-4 4-6 8-6s8 2 8 6'],
  ['clientes.html', 'Clientes', 'M16 11a3 3 0 100-6M9 11a3 3 0 100-6 3 3 0 000 6zM2 20c0-3 3-5 7-5s7 2 7 5M17 15c3 0 5 1.5 5 4'],
];
const page = location.pathname.split('/').pop() || 'agenda.html';
const nav = document.createElement('nav');
nav.className = 'side';
nav.innerHTML = '<b class="brand">Agenda</b>' +
  links.map(([h, t, d]) => `<a href="${h}"${h === page ? ' aria-current="page"' : ''}>${icon(d)}<span>${t}</span></a>`).join('') +
  '<small class="status" id="api-status">API</small>';
document.body.prepend(nav);

fetch(CONFIG.API + '/api/service-provider/list/1').then((r) => r.ok).catch(() => false).then((ok) => {
  const s = document.getElementById('api-status');
  s.className = 'status ' + (ok ? 'ok' : 'off');
  s.textContent = ok ? 'API conectada' : 'API offline';
});
