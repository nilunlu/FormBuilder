'use strict';
const $ = (selector, root = document) => root.querySelector(selector);
const $$ = (selector, root = document) => [...root.querySelectorAll(selector)];
function csrfToken() { return $('#anti-forgery input[name="__RequestVerificationToken"]')?.value || ''; }
async function apiRequest(url, method, data) {
  const options = { method, credentials: 'same-origin', headers: { 'RequestVerificationToken': csrfToken() } };
  if (data !== undefined) { options.headers['Content-Type'] = 'application/json'; options.body = JSON.stringify(data); }
  const result = await fetch(url, options);
  const payload = await result.json().catch(() => ({ error: `HTTP ${result.status}` }));
  if (!result.ok) throw new Error(payload.error || 'Request failed.');
  return payload;
}
window.FormBuilderApi = { apiRequest, csrfToken };

$$('[data-delete-form]').forEach(button => button.addEventListener('click', async () => {
  const id = button.dataset.deleteForm;
  if (!confirm('Delete this form AND all of its submitted responses?')) return;
  try { await apiRequest(`/api/forms/${id}`, 'DELETE'); button.closest('tr')?.remove(); document.dispatchEvent(new Event('formbuilder:formdeleted')); }
  catch (err) { alert(err.message); }
}));
$$('[data-save-user]').forEach(button => button.addEventListener('click', async () => {
  const id = button.dataset.saveUser;
  const role = $(`[data-role-user="${id}"]`)?.value;
  try { await apiRequest(`/admin/users/${id}/role`, 'POST', { role }); location.reload(); }
  catch (err) { alert(err.message); }
}));

// Library filters are client-side only; search continues to use the existing server query.
(() => {
  const filterButtons = $$('[data-filter]');
  if (!filterButtons.length) return;
  const rows = $$('[data-form-row]');
  const countLabel = $('#visible-forms-count');
  const empty = $('#filter-empty');
  const libraryEmpty = $('#library-empty');
  let active = 'all';
  function applyFilter() {
    let visible = 0;
    for (const row of rows) {
      if (!row.isConnected) continue;
      const show = active === 'all' || row.dataset.publishState === active;
      row.classList.toggle('hidden', !show);
      if (show) visible++;
    }
    if (countLabel) countLabel.textContent = `${visible} form${visible === 1 ? '' : 's'} shown`;
    const anyRemaining = rows.some(row => row.isConnected);
    if (empty) empty.classList.toggle('hidden', visible > 0 || !anyRemaining);
    if (libraryEmpty) libraryEmpty.classList.toggle('hidden', anyRemaining);
  }
  filterButtons.forEach(button => button.addEventListener('click', () => {
    active = button.dataset.filter;
    filterButtons.forEach(b => {
      const selected = b === button;
      b.classList.toggle('active', selected);
      b.setAttribute('aria-pressed', String(selected));
    });
    applyFilter();
  }));
  document.addEventListener('formbuilder:formdeleted', applyFilter);
  applyFilter();
})();
