import { CONFIG } from './config.js';

export class ApiError extends Error {}

async function req(path, { method = 'GET', body } = {}) {
  let r;
  try {
    r = await fetch(CONFIG.API + path, {
      method,
      headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
      body: body ? JSON.stringify(body) : undefined,
    });
  } catch {
    throw new ApiError(`Sem conexão com ${CONFIG.API}. Verifique se a API está rodando e se o CORS permite esta origem.`);
  }
  if (r.status === 204) return null;
  const text = await r.text();
  let data = null;
  try { data = text ? JSON.parse(text) : null; } catch { /* corpo não-JSON */ }
  if (!r.ok) {
    const fields = data?.errors ? Object.values(data.errors).flat().join(' ') : '';
    throw new ApiError(fields || data?.detail || data?.title || `Erro ${r.status}`);
  }
  return data;
}

const crud = (base) => ({
  list: () => req(`${base}/list/25`),
  get: (id) => req(`${base}/${id}`),
  save: (body, id) => req(id ? `${base}/${id}` : base, { method: id ? 'PUT' : 'POST', body }),
  del: (id) => req(`${base}/${id}`, { method: 'DELETE' }),
});

export const api = {
  providers: crud('/api/service-provider'),
  customers: crud('/customers'),
  appts: {
    search: (q) => req('/appointment?' + new URLSearchParams(q)),
    free: (id, start, end, duration) =>
      req(`/appointment/provider/${id}/free-slots?` + new URLSearchParams({ start, end, duration })),
    create: (body) => req('/appointment', { method: 'POST', body }),
    update: (id, body) => req(`/appointment/${id}`, { method: 'PUT', body }),
    cancel: (id) => req(`/appointment/${id}/cancel`, { method: 'PATCH' }),
  },
};
