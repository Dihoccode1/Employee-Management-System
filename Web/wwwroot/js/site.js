const details_dialog = document.querySelector('#payroll-details');
if (details_dialog?.dataset.autoOpen === 'true') details_dialog.showModal();
const details_button = document.querySelector('[data-open-details]');
if (details_button) details_button.onclick = () => details_dialog?.showModal();

document.querySelectorAll('tbody tr[data-details-url]').forEach(row => {
  row.addEventListener('click', event => {
    if (event.ctrlKey || event.metaKey || event.shiftKey) return;
    if (new URL(window.location.href).searchParams.get('mode') === 'edit') {
      const selection = row.querySelector('a.employee-link');
      if (!event.target.closest('a') && selection) window.location.assign(selection.href);
      return;
    }
    if (event.target.closest('a')) event.preventDefault();
    document.querySelector('tr.is-selected')?.classList.remove('is-selected');
    row.classList.add('is-selected');
    if (details_button) {
      details_button.disabled = false;
      details_button.onclick = () => window.location.assign(row.dataset.detailsUrl);
    }
  });
  row.addEventListener('dblclick', () => window.location.assign(row.dataset.detailsUrl));
});

const period_form = document.querySelector('[data-period-form]');
const period_type = period_form?.querySelector('[data-period-type]');
function update_period() {
  const kind = period_type?.value ?? 'month';
  if (period_form) {
    period_form.querySelector('[data-month-field]').hidden = kind !== 'month';
    period_form.querySelector('[data-quarter-field]').hidden = kind !== 'quarter';
  }
}
period_type?.addEventListener('change', update_period);
update_period();
period_form?.addEventListener('change', () => {
  const actions = document.querySelector('[data-company-actions]');
  document.querySelectorAll('[data-company-actions] button[type="submit"], .payroll-edit-form button[type="submit"]').forEach(button => { button.disabled = true; });
  actions?.querySelectorAll('a').forEach(link => { link.setAttribute('aria-disabled', 'true'); link.removeAttribute('href'); });
  if (period_form.checkValidity()) period_form.requestSubmit();
});

const quick_form = document.querySelector('[data-quick-search]');
const quick_input = quick_form?.querySelector('[name="quick_search"]');
const selected_employee = quick_form?.querySelector('[name="selected_employee_id"]');
const suggestions = document.querySelector('#employee-suggestions');
const employee_options = JSON.parse(document.querySelector('#employee-options')?.textContent ?? '[]');
const normalize = value => value.normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/đ/g, 'd').replace(/Đ/g, 'D').toLowerCase();
let active_suggestion = -1;
function close_suggestions() {
  if (suggestions) suggestions.hidden = true;
  quick_input?.setAttribute('aria-expanded', 'false');
  quick_input?.removeAttribute('aria-activedescendant');
  active_suggestion = -1;
}
function choose_employee(employee) {
  quick_input.value = employee.name;
  selected_employee.value = employee.id;
  close_suggestions();
  quick_form.requestSubmit();
}
quick_input?.addEventListener('input', () => {
  selected_employee.value = '';
  const keyword = normalize(quick_input.value.trim());
  const matches = keyword ? employee_options.filter(employee => normalize(employee.name).includes(keyword)).slice(0, 30) : [];
  suggestions.replaceChildren(); active_suggestion = -1;
  matches.forEach((employee, index) => {
    const button = document.createElement('button');
    button.type = 'button'; button.textContent = employee.name;
    button.id = `employee-option-${index}`; button.setAttribute('role', 'option');
    button.addEventListener('click', () => choose_employee(employee));
    suggestions.append(button);
  });
  suggestions.hidden = !matches.length;
  quick_input.setAttribute('aria-expanded', String(matches.length > 0));
});
quick_input?.addEventListener('keydown', event => {
  const options = [...suggestions.children];
  if (event.key === 'Escape') { close_suggestions(); return; }
  if (!suggestions.hidden && ['ArrowDown', 'ArrowUp'].includes(event.key)) {
    event.preventDefault();
    active_suggestion = (active_suggestion + (event.key === 'ArrowDown' ? 1 : -1) + options.length) % options.length;
    options.forEach((option, index) => option.setAttribute('aria-selected', String(index === active_suggestion)));
    quick_input.setAttribute('aria-activedescendant', options[active_suggestion].id);
    options[active_suggestion].scrollIntoView({ block: 'nearest' });
  }
  if (event.key === 'Enter' && active_suggestion >= 0 && !suggestions.hidden) {
    event.preventDefault(); options[active_suggestion].click();
  }
});
document.addEventListener('click', event => { if (!event.target.closest('.employee-search')) close_suggestions(); });

document.querySelectorAll('form:not([method="dialog"])').forEach(form => {
  form.addEventListener('submit', () => {
    document.querySelector('.loading-notice').hidden = false;
    document.body.setAttribute('aria-busy', 'true');
    setTimeout(() => form.querySelectorAll('button[type="submit"]').forEach(button => { button.disabled = true; }), 0);
  });
});
window.addEventListener('pageshow', event => { if (event.persisted) window.location.reload(); });
