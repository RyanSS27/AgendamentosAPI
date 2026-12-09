export const $ = (s, r = document) => r.querySelector(s);
export const esc = (s) => String(s ?? '').replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

export function toast(msg, isErr) {
  const t = Object.assign(document.createElement('div'), { className: 'toast' + (isErr ? ' err' : ''), textContent: msg });
  t.setAttribute('role', 'status');
  document.body.append(t);
  setTimeout(() => t.remove(), 4500);
}

// Modal baseado em <dialog>. onSubmit recebe os campos do formulário; erros da API aparecem no próprio modal.
export function dialog(title, html, { ok = 'Salvar', onSubmit, danger, actions = [], closeLabel = 'Cancelar' } = {}) {
  const d = document.createElement('dialog');
  d.innerHTML = `<form method="dialog"><header><h2>${esc(title)}</h2><button type="button" class="x" aria-label="Fechar">×</button></header>
  <div class="body">${html}</div><p class="err" hidden></p>
  <footer><button type="button" class="btn x">${esc(closeLabel)}</button>${onSubmit ? `<button class="btn ${danger ? 'danger' : 'p'}">${esc(ok)}</button>` : ''}</footer></form>`;
  document.body.append(d);
  const foot = d.querySelector('footer');
  actions.forEach((a) => {
    const b = Object.assign(document.createElement('button'), { type: 'button', className: 'btn ' + (a.cls || ''), textContent: a.label });
    b.onclick = () => a.fn(d);
    foot.prepend(b);
  });
  d.querySelectorAll('.x').forEach((b) => (b.onclick = () => d.close()));
  d.onclose = () => d.remove();
  d.querySelector('form').onsubmit = async (e) => {
    e.preventDefault();
    if (!onSubmit) return;
    const btn = foot.lastElementChild;
    btn.disabled = true;
    try {
      await onSubmit(Object.fromEntries(new FormData(e.target)), d);
      d.close();
    } catch (x) {
      const p = d.querySelector('.err');
      p.textContent = x.message;
      p.hidden = false;
      btn.disabled = false;
    }
  };
  d.showModal();
  return d;
}

// Expediente (TimeOnly) é guardado em UTC pela API; o usuário digita e vê o horário local.
const p2 = (n) => String(n).padStart(2, '0');
export function utcToLocal(t) {
  const [h, m] = t.split(':'); const d = new Date(); d.setUTCHours(+h, +m, 0, 0);
  return `${p2(d.getHours())}:${p2(d.getMinutes())}`;
}
export function localToUtc(t) {
  const [h, m] = t.split(':'); const d = new Date(); d.setHours(+h, +m, 0, 0);
  return `${p2(d.getUTCHours())}:${p2(d.getUTCMinutes())}`;
}
