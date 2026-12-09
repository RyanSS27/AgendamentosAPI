import { api } from './api.js';
import { $, esc, toast, dialog, utcToLocal, localToUtc } from './ui.js';

// Cada recurso é descrito por dados: para adaptar a outro negócio, basta editar os campos.
const defs = {
  agendas: {
    api: api.providers, novo: 'Nova agenda', vazio: 'Nenhuma agenda cadastrada. Use “Nova agenda”.', detalhes: true,
    campos: [['name', 'Nome', 'text'], ['cpf', 'CPF', 'text'], ['email', 'E-mail', 'email'],
      ['calendarId', 'ID do Google Calendar (necessário para agendar)', 'text', true],
      ['workStartTime', 'Início do expediente', 'time'], ['workEndTime', 'Fim do expediente', 'time']],
    sub: (i) => (i.workStartTime ? `${utcToLocal(i.workStartTime.slice(0, 5))} às ${utcToLocal(i.workEndTime.slice(0, 5))}` : ''),
    note: (i) => (i.workStartTime ? (i.calendarId ? '<p class="note">Google Calendar conectado</p>' : '<p class="note bad">Sem Google Calendar vinculado</p>') : ''),
    extra: (i) => `<a class="btn p" href="agenda.html?provider=${i.id}">Abrir agenda</a>`,
    out: (f) => ({ ...f, calendarId: f.calendarId || null, workStartTime: localToUtc(f.workStartTime), workEndTime: localToUtc(f.workEndTime) }),
  },
  clientes: {
    api: api.customers, novo: 'Novo cliente', vazio: 'Nenhum cliente cadastrado. Use “Novo cliente”.',
    campos: [['name', 'Nome', 'text'], ['cpf', 'CPF', 'text'], ['phoneNumbers', 'Telefones (separados por vírgula)', 'text']],
    sub: (i) => (i.cpf || '').replace(/(\d{3})(\d{3})(\d{3})(\d{2})/, '$1.$2.$3-$4'),
    note: () => '', extra: () => '',
    out: (f) => ({ ...f, phoneNumbers: f.phoneNumbers.split(',').map((s) => s.trim()).filter(Boolean) }),
  },
};
const def = defs[document.body.dataset.page];
let items = [];

const val = (n, v) => (Array.isArray(v) ? v.join(', ') : /Time$/.test(n) && v ? utcToLocal(v.slice(0, 5)) : v ?? '');
const fields = (item) => def.campos
  .map(([n, l, t, opt]) => `<label>${l}<input name="${n}" type="${t}" value="${esc(val(n, item?.[n]))}"${opt ? '' : ' required'}></label>`).join('');
const ini = (n) => n.split(/\s+/).filter(Boolean).slice(0, 2).map((s) => s[0]).join('').toUpperCase();

async function form(item) {
  try { if (item) item = await def.api.get(item.id); } catch (e) { return toast(e.message, true); }
  dialog(item ? 'Editar' : def.novo, fields(item), {
    onSubmit: async (f) => { await def.api.save(def.out(f), item?.id); toast('Salvo com sucesso'); load(); },
  });
}

function draw() {
  const q = $('#q').value.trim().toLowerCase(), digits = q.replace(/\D/g, ''), f = $('#f').value;
  const rows = items
    .filter((i) => (!f || String(+i.isActive) === f)
      && (!q || i.name.toLowerCase().includes(q) || (i.email || '').toLowerCase().includes(q) || (digits && (i.cpf || '').includes(digits))))
    .sort((a, b) => a.name.localeCompare(b.name, 'pt-BR'));
  $('#count').textContent = `${rows.length} de ${items.length}`;
  $('#list').innerHTML = rows.length
    ? rows.map((i) => `<article class="card" data-id="${i.id}"><div class="who"><span class="av">${esc(ini(i.name))}</span><div>
      <h3>${esc(i.name)}<span class="chip${i.isActive ? '' : ' off'}">${i.isActive ? 'Ativo' : 'Inativo'}</span></h3><p class="mut">${esc(def.sub(i))}</p></div></div>
      ${def.note(i)}<div class="row">${def.extra(i)}<button class="btn" data-a="e">Editar</button><button class="btn" data-a="d">Excluir</button></div></article>`).join('')
    : `<p class="empty">${items.length ? 'Nada encontrado para essa busca.' : def.vazio}</p>`;
}

async function load() {
  try { items = await def.api.list(); } catch (e) { toast(e.message, true); }
  draw();
  if (def.detalhes) { // a listagem é resumida: busca expediente e calendário de cada prestador
    const full = await Promise.allSettled(items.map((i) => def.api.get(i.id)));
    items = items.map((i, n) => (full[n].status === 'fulfilled' ? { ...i, ...full[n].value } : i));
    draw();
  }
}

$('#new').onclick = () => form();
$('#q').oninput = draw;
$('#f').onchange = draw;
$('#list').onclick = (e) => {
  const b = e.target.closest('[data-a]');
  if (!b) return;
  const item = items.find((i) => i.id === b.closest('.card').dataset.id);
  if (b.dataset.a === 'e') return form(item);
  dialog('Excluir registro?', `<p>${esc(item.name)} será removido permanentemente.</p>`, {
    ok: 'Excluir', danger: true,
    onSubmit: async () => { await def.api.del(item.id); toast('Registro excluído'); load(); },
  });
};
load();
