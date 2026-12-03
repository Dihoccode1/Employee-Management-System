// JavaScript chỉ bổ sung thao tác giao diện; tính lương, lưu, xóa và lọc nằm trong C# PageModel.
document.querySelector('[data-penalty-rule]')?.addEventListener('change', event_args => {
  const selection = event_args.target.selectedOptions[0];
  if (!selection?.value) return;
  document.querySelector('[name="input.Penalty"]').value = selection.dataset.amount;
  document.querySelector('[name="input.PenaltyReason"]').value = selection.dataset.reason;
});
document.querySelectorAll('tbody tr').forEach(row => {
  // Bấm vùng trống trên dòng cũng mở liên kết chọn bảng lương giống bấm tên nhân viên.
  row.addEventListener('click', event_args => {
    // Để trình duyệt tự xử lý khi bấm lien_ket hoặc giữ Ctrl/Shift để mở tab mới.
    if (event_args.target.closest('a') || event_args.ctrlKey || event_args.metaKey || event_args.shiftKey || event_args.altKey) return;
    // Lấy URL do Razor tạo, giữ lại bộ lọc và mã bản ghi đã chọn.
    const link = row.querySelector('a.employee-link');
    // Điều hướng GET về trang Razor; không gọi fetch hoặc gửi lệnh cập nhật database.
    if (link) window.location.assign(link.href);
  });
});

// Ô tìm nhanh hoạt động khi gõ giống app; server Razor vẫn lọc bằng BUS.
const quick_search_form = document.querySelector('form[data-quick-search]');
const quick_search_input = quick_search_form?.querySelector('input[name="quick_search"]');
let search_timer;
quick_search_input?.addEventListener('input', () => {
  clearTimeout(search_timer);
  search_timer = setTimeout(() => {
    // Nhớ vị trí con trỏ để có thể gõ tiếp sau khi GET dựng lại trang.
    sessionStorage.setItem('payroll_quick_search_caret', String(quick_search_input.selectionStart ?? quick_search_input.value.length));
    quick_search_form.requestSubmit();
  }, 450);
});
const caret_position = sessionStorage.getItem('payroll_quick_search_caret');
if (caret_position !== null && quick_search_input) {
  sessionStorage.removeItem('payroll_quick_search_caret');
  quick_search_input.focus();
  const index = Math.min(Number(caret_position), quick_search_input.value.length);
  quick_search_input.setSelectionRange(index, index);
}
