import { CONFIG } from './config.js';
fetch(CONFIG.API + '/api/service-provider/list/1').then((r) => r.ok).catch(() => false).then((ok) => {
  const s = document.getElementById('api-status');
  s.className = 'status ' + (ok ? 'ok' : 'off');
  s.textContent = ok ? 'API conectada' : 'API offline';
});
