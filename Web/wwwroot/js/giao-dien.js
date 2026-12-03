// JavaScript chỉ bổ sung thao tác giao diện; tính lương, lưu, xóa và lọc nằm trong C# PageModel.
document.querySelector('[data-quy-dinh-phat]')?.addEventListener('change', su_kien => {
  const chon = su_kien.target.selectedOptions[0];
  if (!chon?.value) return;
  document.querySelector('[name="input.TienPhat"]').value = chon.dataset.soTien;
  document.querySelector('[name="input.LyDoPhat"]').value = chon.dataset.lyDo;
});
document.querySelectorAll('tbody tr').forEach(dong => {
  // Bấm vùng trống trên dòng cũng mở liên kết chọn bảng lương giống bấm tên nhân viên.
  dong.addEventListener('click', su_kien => {
    // Để trình duyệt tự xử lý khi bấm lien_ket hoặc giữ Ctrl/Shift để mở tab mới.
    if (su_kien.target.closest('a') || su_kien.ctrlKey || su_kien.metaKey || su_kien.shiftKey || su_kien.altKey) return;
    // Lấy URL do Razor tạo, giữ lại bộ lọc và mã bản ghi đã chọn.
    const lien_ket = dong.querySelector('a.chon-nhan-vien');
    // Điều hướng GET về trang Razor; không gọi fetch hoặc gửi lệnh cập nhật database.
    if (lien_ket) window.location.assign(lien_ket.href);
  });
});

// Ô tìm nhanh hoạt động khi gõ giống app; server Razor vẫn lọc bằng BUS.
const bieu_mau_tim_nhanh = document.querySelector('form[data-tim-nhanh]');
const o_tim_nhanh = bieu_mau_tim_nhanh?.querySelector('input[name="quick_search"]');
let bo_dem_gio_tim;
o_tim_nhanh?.addEventListener('input', () => {
  clearTimeout(bo_dem_gio_tim);
  bo_dem_gio_tim = setTimeout(() => {
    // Nhớ vị trí con trỏ để có thể gõ tiếp sau khi GET dựng lại trang.
    sessionStorage.setItem('vi_tri_tim_nhanh_bang_luong', String(o_tim_nhanh.selectionStart ?? o_tim_nhanh.value.length));
    bieu_mau_tim_nhanh.requestSubmit();
  }, 450);
});
const vi_tri_con_tro = sessionStorage.getItem('vi_tri_tim_nhanh_bang_luong');
if (vi_tri_con_tro !== null && o_tim_nhanh) {
  sessionStorage.removeItem('vi_tri_tim_nhanh_bang_luong');
  o_tim_nhanh.focus();
  const vi_tri = Math.min(Number(vi_tri_con_tro), o_tim_nhanh.value.length);
  o_tim_nhanh.setSelectionRange(vi_tri, vi_tri);
}
