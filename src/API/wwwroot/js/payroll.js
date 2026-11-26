import { payroll_api } from './services/payroll-api.js';

const by_id = id => document.getElementById(id);
const form = by_id('payroll-form');
const search_dialog = by_id('search-dialog');
const delete_dialog = by_id('delete-dialog');
const number_format = new Intl.NumberFormat('vi-VN', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
const output_fields = [
  ['employee-name', 'employeeName'], ['salary-month', 'salaryMonth'],
  ['salary-year', 'salaryYear'], ['salary-quarter', 'salaryQuarter'],
  ['work-days', 'workDays'], ['base-salary', 'baseSalary'],
  ['holiday-bonus', 'holidayBonus'], ['project-bonus', 'projectBonus'],
  ['seniority-allowance', 'seniorityAllowance'], ['project-allowance', 'projectAllowance'],
  ['net-salary', 'netSalary']
];
const table_fields = [
  'id', 'employeeName', 'salaryMonth', 'salaryYear', 'salaryQuarter', 'workDays',
  'baseSalary', 'holidayBonus', 'projectBonus', 'seniorityAllowance',
  'projectAllowance', 'netSalary', 'positionAllowance', 'penalty', 'status'
];
const decimal_fields = new Set([
  'workDays', 'baseSalary', 'holidayBonus', 'projectBonus', 'seniorityAllowance',
  'projectAllowance', 'netSalary', 'positionAllowance', 'penalty'
]);
let payroll_records = [];
let editing_id = 0;
let busy = false;
let loaded = false;
let advanced_filter = { use_amount: false, join: 'and', comparison: 'eq', amount: 0, negate: false };

function show_message(message, error = false) {
  by_id('page-message').textContent = message;
  by_id('page-message').classList.toggle('error', error);
}

function update_controls() {
  for (const control of form.querySelectorAll('button, input, select')) control.disabled = busy;
  by_id('new-payroll').disabled = busy || !loaded;
  const has_monthly = by_id('monthly-attendance').options.length > 1;
  by_id('save-payroll').disabled = busy || !loaded || !has_monthly;
  by_id('preview-payroll').disabled = busy || !loaded || !has_monthly;
  by_id('delete-payroll').disabled = busy || !editing_id;
  by_id('management-panel').setAttribute('aria-busy', String(busy));
}

async function run_action(action) {
  if (busy) return;
  busy = true;
  update_controls();
  try {
    await action();
  } catch (error) {
    show_message(error.message, true);
  } finally {
    busy = false;
    update_controls();
  }
}

function clear_result() {
  for (const [element_id] of output_fields) by_id(element_id).value = '';
}

function show_result(record) {
  for (const [element_id, field] of output_fields) {
    by_id(element_id).value = decimal_fields.has(field) ? number_format.format(record[field]) : record[field];
  }
}

function start_new() {
  editing_id = 0;
  by_id('monthly-attendance').value = '';
  by_id('position-allowance').value = '0';
  by_id('penalty').value = '0';
  by_id('payroll-status').value = 'Chờ chi trả';
  clear_result();
  by_id('record-label').textContent = 'Đang thêm mới';
  for (const row of by_id('payroll-rows').rows) {
    row.classList.remove('selected');
    row.setAttribute('aria-selected', 'false');
  }
  update_controls();
}

function select_record(record) {
  if (busy) return;
  editing_id = record.id;
  by_id('monthly-attendance').value = record.monthlyAttendanceId;
  by_id('position-allowance').value = record.positionAllowance;
  by_id('penalty').value = record.penalty;
  by_id('payroll-status').value = record.status;
  by_id('record-label').textContent = `Đang sửa mã ${editing_id}`;
  show_result(record);
  for (const row of by_id('payroll-rows').rows) {
    const selected = Number(row.dataset.id) === editing_id;
    row.classList.toggle('selected', selected);
    row.setAttribute('aria-selected', String(selected));
  }
  update_controls();
  show_message(`Đã chọn bảng lương mã ${editing_id}.`);
}

function matches_search(record) {
  const keyword = by_id('search').value.trim().toLocaleLowerCase('vi');
  const text = `${record.employeeName} ${String(record.salaryMonth).padStart(2, '0')}/${record.salaryYear} ${record.status}`;
  let matches = text.toLocaleLowerCase('vi').includes(keyword);
  if (advanced_filter.use_amount) {
    const amount = record.netSalary;
    const value = advanced_filter.amount;
    const comparisons = { eq: amount === value, ne: amount !== value, gt: amount > value,
      ge: amount >= value, lt: amount < value, le: amount <= value };
    const amount_matches = comparisons[advanced_filter.comparison];
    matches = advanced_filter.join === 'and' ? matches && amount_matches : matches || amount_matches;
  }
  return advanced_filter.negate ? !matches : matches;
}

function render_records() {
  const records = payroll_records.filter(matches_search);
  const rows = by_id('payroll-rows');
  rows.replaceChildren();
  for (const record of records) {
    const row = document.createElement('tr');
    row.dataset.id = record.id;
    row.setAttribute('aria-selected', String(record.id === editing_id));
    row.classList.toggle('selected', record.id === editing_id);
    row.addEventListener('click', () => select_record(record));
    for (const field of table_fields) {
      const cell = document.createElement('td');
      if (field === 'employeeName') {
        // Nút trong ô cho phép chọn dòng bằng bàn phím, giống thao tác bấm dòng trên app.
        const button = document.createElement('button');
        button.type = 'button';
        button.className = 'employee-select';
        button.textContent = record.employeeName;
        button.setAttribute('aria-label', `Chọn bảng lương mã ${record.id}: ${record.employeeName}`);
        cell.append(button);
      } else {
        cell.textContent = decimal_fields.has(field) ? number_format.format(record[field]) : record[field];
      }
      if (decimal_fields.has(field)) cell.className = 'number';
      row.append(cell);
    }
    rows.append(row);
  }
  by_id('empty-state').hidden = !loaded || records.length > 0;
  by_id('empty-state').textContent = payroll_records.length ? 'Không có bản ghi phù hợp.' : 'Chưa có bảng lương.';
  return records.length;
}

function apply_search() {
  start_new();
  show_message(`Đang hiển thị ${render_records()} bản ghi.`);
}

async function load_records() {
  const [records, monthly_records] = await Promise.all([payroll_api.list(), payroll_api.monthlyAttendance()]);
  payroll_records = records;
  loaded = true;
  const monthly_select = by_id('monthly-attendance');
  monthly_select.replaceChildren(new Option('Chọn chấm công tháng', ''));
  for (const record of monthly_records) {
    monthly_select.add(new Option(`${record.employeeName} · ${String(record.month).padStart(2, '0')}/${record.year}`, String(record.id)));
  }
  apply_search();
  if (!monthly_records.length) show_message('Chưa có chấm công tháng để lập bảng lương.');
}

function request_values() {
  return {
    monthlyAttendanceId: Number(by_id('monthly-attendance').value),
    positionAllowance: Number(by_id('position-allowance').value),
    penalty: Number(by_id('penalty').value),
    status: by_id('payroll-status').value.trim()
  };
}

// Các khoản tiền được tính tại BUS qua API; trình duyệt chỉ nhập và hiển thị kết quả.
by_id('preview-payroll').addEventListener('click', () => {
  if (!form.reportValidity()) return;
  const values = request_values();
  run_action(async () => {
    show_result(await payroll_api.preview(values));
    show_message('Đã tính lương. Kết quả chưa được lưu.');
  });
});

form.addEventListener('submit', event => {
  event.preventDefault();
  if (busy) return;
  const values = request_values();
  run_action(async () => {
    const saved = await payroll_api.save(editing_id, values);
    // Giữ mã vừa lưu nếu việc tải lại thất bại, tránh tạo trùng ở lần bấm Lưu kế tiếp.
    editing_id = saved.id;
    by_id('record-label').textContent = `Đang sửa mã ${editing_id}`;
    try {
      await load_records();
    } catch (error) {
      throw new Error(`Đã lưu mã ${saved.id} nhưng chưa tải lại được. ${error.message}`);
    }
    show_message(`Đã lưu bản ghi mã ${saved.id}.`);
  });
});

by_id('new-payroll').addEventListener('click', () => {
  start_new();
  show_message('Đang thêm mới bảng lương.');
  by_id('monthly-attendance').focus();
});
by_id('reload-payroll').addEventListener('click', () => run_action(load_records));
by_id('search').addEventListener('input', apply_search);
by_id('search').addEventListener('keydown', event => {
  if (event.key === 'Enter') event.preventDefault();
});
for (const element_id of ['monthly-attendance', 'position-allowance', 'penalty', 'payroll-status']) {
  by_id(element_id).addEventListener('input', () => {
    clear_result();
    show_message('Bấm Tính lương để cập nhật kết quả. Lưu sẽ tính lại từ dữ liệu hiện tại.');
  });
}

by_id('delete-payroll').addEventListener('click', () => {
  if (!editing_id || busy) return;
  by_id('delete-description').textContent = `Xóa bản ghi bảng lương mã ${editing_id} đang chọn?`;
  delete_dialog.returnValue = 'cancel';
  delete_dialog.showModal();
});
delete_dialog.addEventListener('close', () => {
  if (delete_dialog.returnValue !== 'confirm') return;
  const deleting_id = editing_id;
  run_action(async () => {
    await payroll_api.remove(deleting_id);
    start_new();
    try {
      await load_records();
    } catch (error) {
      throw new Error(`Đã xóa mã ${deleting_id} nhưng chưa tải lại được. ${error.message}`);
    }
    show_message(`Đã xóa bản ghi mã ${deleting_id}.`);
  });
});

function update_amount_controls() {
  const enabled = by_id('use-amount').checked;
  for (const element_id of ['search-join', 'search-comparison', 'search-amount']) by_id(element_id).disabled = !enabled;
}
by_id('advanced-search').addEventListener('click', () => {
  by_id('use-amount').checked = advanced_filter.use_amount;
  by_id('search-join').value = advanced_filter.join;
  by_id('search-comparison').value = advanced_filter.comparison;
  by_id('search-amount').value = advanced_filter.amount;
  by_id('search-negate').checked = advanced_filter.negate;
  update_amount_controls();
  search_dialog.showModal();
});
by_id('use-amount').addEventListener('change', update_amount_controls);
by_id('cancel-search').addEventListener('click', () => search_dialog.close());
by_id('search-form').addEventListener('submit', event => {
  event.preventDefault();
  advanced_filter = {
    use_amount: by_id('use-amount').checked, join: by_id('search-join').value,
    comparison: by_id('search-comparison').value, amount: Number(by_id('search-amount').value),
    negate: by_id('search-negate').checked
  };
  search_dialog.close();
  apply_search();
});
by_id('reset-search').addEventListener('click', () => {
  advanced_filter = { use_amount: false, join: 'and', comparison: 'eq', amount: 0, negate: false };
  search_dialog.close();
  apply_search();
});

run_action(load_records);
