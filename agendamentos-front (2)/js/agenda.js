import { api } from './api.js';
import { $, esc, toast, dialog, utcToLocal } from './ui.js';

const H = 56; // altura de 1h no grid (px) — mantenha igual ao CSS (.slots / .hours div)
const pad = (n) => String(n).padStart(2, '0');
const iso = (d) => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
const tm = (d) => `${pad(d.getHours())}:${pad(d.getMinutes())}`;
const add = (d, n) => { const r = new Date(d); r.setDate(r.getDate() + n); return r; };
const lmin = (t) => { const [h, m] = utcToLocal(t.slice(0, 5)).split(':'); return +h * 60 + +m; }; // expediente UTC -> minutos locais
const lm = (d) => d.getHours() * 60 + d.getMinutes();
const dur = (m) => `${pad(Math.floor(m / 60))}:${pad(m % 60)}:00`;
const ttl = (x) => x.appointmentTitle || x.title;
const st = { view: innerWidth < 720 ? 'day' : 'week', day: new Date(), dur: 30, appts: [], free: {}, cust: {}, custList: [], prov: null };
const cname = (id) => st.cust[id] || 'Cliente';
const STATUS = { Scheduled: 'Agendado', Completed: 'Concluído', Canceled: 'Cancelado' };
const wd = (d, o) => d.toLocaleDateString('pt-BR', o);

function range() {
  const d = new Date(st.day); d.setHours(0, 0, 0, 0);
  if (st.view === 'day') return [d, d];
  if (st.view === 'week') { const s = add(d, -((d.getDay() + 6) % 7)); return [s, add(s, 6)]; }
  return [new Date(d.getFullYear(), d.getMonth(), 1), new Date(d.getFullYear(), d.getMonth() + 1, 0)];
}

async function load() {
  if (!st.prov) return render();
  const [a, b] = range();
  $('#cal').classList.add('busy');
  st.free = {};
  try {
    const all = [];
    for (let p = 1; ; p++) {
      const r = await api.appts.search({ providerId: st.prov.id, periodStart: a.toISOString(), periodEnd: add(b, 1).toISOString(), pageSize: 25, page: p });
      all.push(...r.items);
      if (!r.items.length || all.length >= r.totalCount) break;
    }
    st.appts = all.filter((x) => x.status !== 'Canceled');
    const now = new Date(), s = a > now ? a : now, e = add(b, 1);   // intervalo [s, e) em instantes
    if (st.prov.calendarId && s < e) {
      const day = (d) => d.toISOString().slice(0, 10);              // a API recebe datas em UTC
      const f = await api.appts.free(st.prov.id, day(s), day(new Date(+e - 1)), dur(st.dur));
      f.days.flatMap((d) => d.timePeriods).filter((p) => new Date(p.end) > now)
        .forEach((p) => { (st.free[iso(new Date(p.start))] ||= []).push(p); }); // reagrupa por dia local
    }
  } catch (e) { toast(e.message, true); }
  $('#cal').classList.remove('busy');
  render();
}

function render() {
  const [a, b] = range();
  $('#period').textContent = st.view === 'month' ? wd(a, { month: 'long', year: 'numeric' })
    : st.view === 'day' ? wd(a, { weekday: 'long', day: 'numeric', month: 'long' })
    : `${wd(a, { day: 'numeric', month: 'short' })} – ${wd(b, { day: 'numeric', month: 'short' })}`;
  document.querySelectorAll('#views button').forEach((x) => x.setAttribute('aria-pressed', x.dataset.v === st.view));
  const w = $('#warn');
  w.hidden = !st.prov || !!st.prov.calendarId;
  w.textContent = 'Este prestador não tem calendarId: os horários livres e novos agendamentos ficam indisponíveis.';
  $('#cal').innerHTML = !st.prov ? '<p class="empty">Cadastre um prestador para abrir a agenda.</p>'
    : st.view === 'month' ? month() : grid(st.view === 'day' ? [a] : Array.from({ length: 7 }, (_, i) => add(a, i)));
}

function grid(days) {
  const p = st.prov, keys = new Set(days.map(iso));
  const ls = lmin(p.workStartTime), le = lmin(p.workEndTime), wrap = le <= ls;   // turno que vira o dia no horário local
  let lo = wrap ? 0 : Math.floor(ls / 60), hi = wrap ? 24 : Math.ceil(le / 60);
  st.appts.forEach((x) => {
    const s = new Date(x.start);
    if (!keys.has(iso(s))) return;
    lo = Math.min(lo, s.getHours());
    hi = Math.max(hi, Math.min(24, Math.ceil((s.getHours() * 60 + s.getMinutes() + (new Date(x.end) - s) / 60000) / 60)));
  });
  const y = (m) => ((m - lo * 60) / 60) * H;
  const cols = days.map((d) => {
    const k = iso(d);
    const free = (st.free[k] || []).map((f) => { const a = lm(new Date(f.start)), b = lm(new Date(f.end)) || 1440;
      return `<div class="free" data-d="${k}" data-a="${a}" data-b="${b}" style="top:${y(a)}px;height:${((b - a) / 60) * H}px" title="Horário livre — clique para agendar"></div>`; }).join('');
    const appts = st.appts.filter((x) => iso(new Date(x.start)) === k).map((x) => {
      const s = new Date(x.start), e = new Date(x.end);
      return `<button class="appt ${x.status}" data-id="${x.id}" style="top:${y(s.getHours() * 60 + s.getMinutes())}px;height:${Math.max(((e - s) / 3600000) * H, 24)}px"><b>${esc(ttl(x))}</b><span>${tm(s)}–${tm(e)} · ${esc(cname(x.customerId))}</span></button>`; }).join('');
    return `<div class="col${k === iso(new Date()) ? ' today' : ''}"><div class="colh"><small>${wd(d, { weekday: 'short' })}</small><b>${d.getDate()}</b></div><div class="slots" style="height:${(hi - lo) * H}px">${free}${appts}</div></div>`;
  }).join('');
  const hours = Array.from({ length: hi - lo }, (_, i) => `<div>${pad(lo + i)}:00</div>`).join('');
  return `<div class="tg" style="--n:${days.length}"><div class="hours">${hours}</div>${cols}</div>`;
}

function month() {
  const [a] = range(), first = add(a, -((a.getDay() + 6) % 7));
  const head = ['seg', 'ter', 'qua', 'qui', 'sex', 'sáb', 'dom'].map((x) => `<div class="mh">${x}</div>`).join('');
  const cells = Array.from({ length: 42 }, (_, i) => {
    const d = add(first, i), k = iso(d), out = d.getMonth() !== a.getMonth();
    const ev = out ? [] : st.appts.filter((x) => iso(new Date(x.start)) === k);
    return `<button class="cell${out ? ' out' : ''}${k === iso(new Date()) ? ' today' : ''}" data-d="${k}"><b>${d.getDate()}</b>
      ${ev.slice(0, 2).map((x) => `<span class="ev">${tm(new Date(x.start))} ${esc(ttl(x))}</span>`).join('')}
      ${ev.length > 2 ? `<span class="mut">+${ev.length - 2}</span>` : ''}${ev.length ? `<span class="n">${ev.length} ag.</span>` : ''}${st.free[k]?.length ? '<span class="dot" title="Há horários livres"></span>' : ''}</button>`;
  }).join('');
  return `<div class="month">${head}${cells}</div>`;
}

function book(day, m) {
  const v = `${day}T${pad(Math.floor(m / 60))}:${pad(m % 60)}`;
  if (!st.custList.length) return toast('Cadastre um cliente antes de agendar.', true);
  dialog('Novo agendamento', `<p class="mut">com ${esc(st.prov.name)}</p>
    <label>Cliente<select name="customerId" required style="width:100%">${st.custList.map((c) => `<option value="${c.id}">${esc(c.name)}</option>`).join('')}</select></label>
    <label>Início<input type="datetime-local" name="start" value="${v}" step="300" required></label>
    <label>Duração<select name="dur" style="width:100%">${[10, 15, 20, 30, 45, 60, 75, 90].map((n) => `<option value="${n}"${n === st.dur ? ' selected' : ''}>${n} min</option>`).join('')}</select></label>
    <label>Título<input name="title" required minlength="3" maxlength="100" placeholder="Ex.: Consulta de rotina"></label>
    <label>Observações<textarea name="observations" maxlength="500" rows="3"></textarea></label>`, {
    ok: 'Agendar',
    onSubmit: async (f) => {
      const s = new Date(f.start), e = new Date(+s + f.dur * 60000);
      await api.appts.create({ providerId: st.prov.id, customerId: f.customerId, start: s.toISOString(), end: e.toISOString(), title: f.title, observations: f.observations || null });
      toast('Agendamento criado e sincronizado com o Google Calendar');
      load();
    },
  });
}

function detail(x) {
  const s = new Date(x.start), e = new Date(x.end);
  const open = x.status === 'Scheduled';
  dialog(ttl(x), `<dl class="dl"><dt>Cliente</dt><dd>${esc(cname(x.customerId))}</dd>
    <dt>Horário</dt><dd>${wd(s, { weekday: 'long', day: 'numeric', month: 'long' })}, ${tm(s)}–${tm(e)}</dd>
    <dt>Status</dt><dd>${STATUS[x.status] || x.status}</dd>
    ${x.observations ? `<dt>Notas</dt><dd>${esc(x.observations)}</dd>` : ''}
    ${x.externalEventId ? '<dt>Calendar</dt><dd>Sincronizado com o Google Calendar</dd>' : ''}</dl>`, {
    closeLabel: 'Fechar',
    actions: open ? [
      { label: 'Editar', fn: (d) => { d.close(); edit(x); } },
      { label: 'Cancelar agendamento', cls: 'danger', fn: (d) => { d.close(); cancel(x); } },
    ] : [],
  });
}

const edit = (x) => dialog('Editar agendamento', `<label>Título<input name="title" required minlength="3" maxlength="100" value="${esc(ttl(x))}"></label>
  <label>Observações<textarea name="observations" maxlength="500" rows="3">${esc(x.observations || '')}</textarea></label>`, {
  onSubmit: async (f) => { await api.appts.update(x.id, { title: f.title, observations: f.observations || null }); toast('Agendamento atualizado'); load(); },
});

const cancel = (x) => dialog('Cancelar agendamento?', `<p>${esc(ttl(x))} será cancelado e removido do Google Calendar.</p>`, {
  ok: 'Cancelar agendamento', danger: true, closeLabel: 'Voltar',
  onSubmit: async () => { await api.appts.cancel(x.id); toast('Agendamento cancelado'); load(); },
});

$('#cal').onclick = (e) => {
  const a = e.target.closest('.appt'), f = e.target.closest('.free'), c = e.target.closest('.cell');
  if (a) return detail(st.appts.find((x) => x.id === a.dataset.id));
  if (f) {
    const A = +f.dataset.a, B = +f.dataset.b, r = f.getBoundingClientRect();
    let m = A + Math.floor((((e.clientY - r.top) / H) * 60) / 15) * 15;
    return book(f.dataset.d, Math.max(A, Math.min(m, B - st.dur)));
  }
  if (c) { st.view = 'day'; st.day = new Date(c.dataset.d + 'T00:00'); load(); }
};

const step = (n) => {
  const d = new Date(st.day);
  if (st.view === 'month') { d.setDate(1); d.setMonth(d.getMonth() + n); } else d.setDate(d.getDate() + n * (st.view === 'week' ? 7 : 1));
  st.day = d; load();
};
$('#prev').onclick = () => step(-1);
$('#next').onclick = () => step(1);
$('#today').onclick = () => { st.day = new Date(); load(); };
$('#views').onclick = (e) => { const b = e.target.closest('button'); if (b) { st.view = b.dataset.v; load(); } };
$('#dur').innerHTML = [15, 30, 45, 60, 90].map((n) => `<option value="${n}"${n === st.dur ? ' selected' : ''}>Atendimento de ${n} min</option>`).join('');
$('#dur').onchange = (e) => { st.dur = +e.target.value; load(); };
$('#prov').onchange = pick;

async function pick() {
  try { st.prov = $('#prov').value ? await api.providers.get($('#prov').value) : null; } catch (e) { toast(e.message, true); }
  load();
}

(async () => {
  try {
    const [ps, cs] = await Promise.all([api.providers.list(), api.customers.list()]);
    st.custList = cs;
    cs.forEach((c) => (st.cust[c.id] = c.name));
    $('#prov').innerHTML = ps.map((p) => `<option value="${p.id}">${esc(p.name)}${p.isActive ? '' : ' (inativo)'}</option>`).join('');
    const want = new URLSearchParams(location.search).get('provider');
    if (want) $('#prov').value = want;
  } catch (e) { toast(e.message, true); }
  pick();
})();
