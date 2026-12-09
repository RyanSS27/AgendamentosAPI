import { api } from './api.js';
import { $, esc, toast } from './ui.js';

const pad = (n) => String(n).padStart(2, '0');
const tm = (d) => `${pad(d.getHours())}:${pad(d.getMinutes())}`;

async function all(q) {
  const out = [];
  for (let p = 1; p <= 8; p++) {
    const r = await api.appts.search({ ...q, pageSize: 25, page: p });
    out.push(...r.items);
    if (!r.items.length || out.length >= r.totalCount) break;
  }
  return out;
}

const h = new Date().getHours();
$('#hello').textContent = h < 12 ? 'Bom dia' : h < 18 ? 'Boa tarde' : 'Boa noite';
$('#date').textContent = new Date().toLocaleDateString('pt-BR', { weekday: 'long', day: 'numeric', month: 'long' });

(async () => {
  try {
    const t0 = new Date(); t0.setHours(0, 0, 0, 0);
    const t1 = new Date(t0); t1.setDate(t1.getDate() + 1);
    const t8 = new Date(t0); t8.setDate(t8.getDate() + 8);
    const [ps, cs, ap] = await Promise.all([
      api.providers.list(), api.customers.list(),
      all({ status: 'Scheduled', periodStart: t0.toISOString(), periodEnd: t8.toISOString() }),
    ]);
    const pn = Object.fromEntries(ps.map((p) => [p.id, p.name]));
    const cn = Object.fromEntries(cs.map((c) => [c.id, c.name]));
    ap.sort((a, b) => new Date(a.start) - new Date(b.start));
    const hoje = ap.filter((x) => new Date(x.start) < t1), prox = ap.filter((x) => new Date(x.start) >= t1);
    $('#stats').innerHTML = [[hoje.length, 'consultas hoje'], [ap.length, 'nos próximos 7 dias'], [ps.filter((p) => p.isActive).length, 'agendas ativas'], [cs.length, 'clientes']]
      .map(([n, l]) => `<div class="stat"><b>${n}</b><span>${l}</span></div>`).join('');
    const item = (x, date) => {
      const s = new Date(x.start);
      return `<div class="li"><time>${date ? s.toLocaleDateString('pt-BR', { weekday: 'short', day: 'numeric' }) + '<small>' + tm(s) + '</small>' : tm(s)}</time>
        <div><b>${esc(x.appointmentTitle || x.title)}</b><small>${esc(cn[x.customerId] || 'Cliente')} · ${esc(pn[x.providerId] || 'Prestador')}</small></div></div>`;
    };
    $('#hoje').innerHTML = hoje.map((x) => item(x)).join('') || '<p class="mut">Nenhuma consulta para hoje.</p>';
    $('#prox').innerHTML = prox.slice(0, 6).map((x) => item(x, true)).join('') || '<p class="mut">Nada agendado nos próximos dias.</p>';
  } catch (e) { toast(e.message, true); }
})();
