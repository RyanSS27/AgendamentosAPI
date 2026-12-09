if (location.protocol === 'file:') document.addEventListener('DOMContentLoaded', () => {
  const b = document.createElement('div');
  b.style.cssText = 'position:fixed;inset:0 0 auto;background:#B42318;color:#fff;padding:12px 16px;z-index:99;font:600 14px system-ui';
  b.textContent = 'Abra por http://localhost, não direto do arquivo. Copie a pasta para o wwwroot da API ou rode "npx serve". Veja o README.md.';
  document.body.append(b);
});
