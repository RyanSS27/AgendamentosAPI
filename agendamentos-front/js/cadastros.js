import { api } from './api.js';
import { $, esc, toast, dialog } from './ui.js';

// Cada recurso é descrito por dados: para adaptar a outro negócio, basta editar os campos.
const defs = {
  prestadores: {
    api: api.providers, novo: 'Novo prestador', vazio: 'Nenhum prestador cadastrado.',
    campos: [['name', 'Nome', 'text'], ['cpf', 'CPF', 'text'], ['email', 'E-mail', 'email'],
      ['calendarId', 'ID do Google Calendar (opcional)', 'text', true],
      ['workStartTime', 'Início do expediente', 'time'], ['workEndTime', 'Fim do expediente', 'time']],
    sub: () => '',
    extra: (i) => `<a class="btn" href="agenda.html?provider=${i.id}">Abrir agenda</a>`,
    out: (f) => ({ ...f, calendarId: f.calendarId || null }),
  },
  clientes: {
    api: api.customers, novo: 'Novo cliente', vazio: 'Nenhum cliente cadastrado.',
    campos: [['name', 'Nome', 'text'], ['cpf', 'CPF', 'text'], ['phoneNumbers', 'Telefones (separados por vírgula)', 'text']],
    sub: (i) => (i.cpf || '').replace(/(\d{3})(\d{3})(\d{3})(\d{2})/, '$1.$2.$3-$4'),
    extra: () => '',
    out: (f) => ({ ...f, phoneNumbers: f.phoneNumbers.split(',').map((s) => s.trim()).filter(Boolean) }),
  },
};
const def = defs[document.body.dataset.page];
let items = [];

const val = (n, v) => (Array.isArray(v) ? v.join(', ') : /Time$/.test(n) && v ? v.slice(0, 5) : v ?? '');
const fields = (item) => def.campos
  .map(([n, l, t, opt]) => `<label>${l}<input name="${n}" type="${t}" value="${esc(val(n, item?.[n]))}"${opt ? '' : ' required'}></label>`)
  .join('');

async function form(item) {
  try {
    if (item) item = await def.api.get(item.id);
  } catch (e) { return toast(e.message, true); }
  dialog(item ? 'Editar' : def.novo, fields(item), {
    onSubmit: async (f) => { await def.api.save(def.out(f), item?.id); toast('Salvo com sucesso'); load(); },
  });
}

function draw() {
  const q = $('#q').value.trim().toLowerCase();
  const rows = items.filter((i) => i.name.toLowerCase().includes(q));
  $('#list').innerHTML = rows.length
    ? rows.map((i) => `<article class="card" data-id="${i.id}"><h3>${esc(i.name)}<span class="chip${i.isActive ? '' : ' off'}">${i.isActive ? 'Ativo' : 'Inativo'}</span></h3>
      <p class="mut">${esc(def.sub(i))}</p><div class="row">${def.extra(i)}<button class="btn" data-a="e">Editar</button><button class="btn" data-a="d">Excluir</button></div></article>`).join('')
    : `<p class="empty">${items.length ? 'Nada encontrado.' : def.vazio}</p>`;
}

async function load() {
  try { items = await def.api.list(); } catch (e) { toast(e.message, true); }
  draw();
}

$('#new').onclick = () => form();
$('#q').oninput = draw;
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
