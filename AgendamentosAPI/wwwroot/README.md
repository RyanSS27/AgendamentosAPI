# Agenda — front end de demonstração

HTML/CSS/JS puro (ES modules), sem build. Edite `js/config.js` se a URL da API mudar.

## Como rodar
**Opção A (sem CORS):** copie esta pasta para `wwwroot/` da API, use `UseDefaultFiles()` + `UseStaticFiles()` e deixe `API: ''` em `js/config.js`. Acesse http://localhost:5032.

**Opção B (servidor separado):** `npx serve -l 5500 .` (ou Live Server) e libere a origem `http://localhost:5500` com CORS na API (`AddCors` / `UseCors`).
