// JavaScript chỉ bổ sung thao tác giao diện; tính lương, lưu, xóa và lọc nằm trong C# PageModel.
document.querySelectorAll('tbody tr').forEach(row => {
  // Bấm vùng trống trên dòng cũng mở liên kết chọn bảng lương giống bấm tên nhân viên.
  row.addEventListener('click', event => {
    // Để trình duyệt tự xử lý khi bấm link hoặc giữ Ctrl/Shift để mở tab mới.
    if (event.target.closest('a') || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
    // Lấy URL do Razor tạo, giữ lại bộ lọc và mã bản ghi đã chọn.
    const link = row.querySelector('a.employee-select');
    // Điều hướng GET về trang Razor; không gọi fetch hoặc gửi lệnh cập nhật database.
    if (link) window.location.assign(link.href);
  });
});

// Ô tìm nhanh hoạt động khi gõ giống app; server Razor vẫn lọc bằng BUS.
const quick_form = document.querySelector('form[data-quick-search]');
const quick_input = quick_form?.querySelector('input[name="quick_search"]');
let search_timer;
quick_input?.addEventListener('input', () => {
  clearTimeout(search_timer);
  search_timer = setTimeout(() => {
    // Nhớ vị trí con trỏ để có thể gõ tiếp sau khi GET dựng lại trang.
    sessionStorage.setItem('payroll_quick_focus', String(quick_input.selectionStart ?? quick_input.value.length));
    quick_form.requestSubmit();
  }, 450);
});
const quick_focus = sessionStorage.getItem('payroll_quick_focus');
if (quick_focus !== null && quick_input) {
  sessionStorage.removeItem('payroll_quick_focus');
  quick_input.focus();
  const position = Math.min(Number(quick_focus), quick_input.value.length);
  quick_input.setSelectionRange(position, position);
}
