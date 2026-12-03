using BUS;

namespace GUI;

internal sealed class ManHinhThongTinLuong : Form
{
    private readonly TabControl _cac_the = new()
    {
        Dock = DockStyle.Fill,
        // Giữ một hàng, có nút cuộn khi cửa sổ hẹp; tránh đổi hàng tab làm lặp bố cục WinForms.
        Multiline = false,
        DrawMode = TabDrawMode.OwnerDrawFixed,
        Padding = new Point(12, 6),
        HotTrack = true
    };

    public ManHinhThongTinLuong(string chuoi_ket_noi, NhanVienBUS nhan_vien_dich_vu)
    {
        Text = "Thông tin lương";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1100, 740);
        MinimumSize = new Size(720, 460);
        Font = new Font("Segoe UI", 9.5f);

        ThemThe("Chấm công ngày", () => new ManHinhChamCong(
            BoTaoDichVu.TaoChamCongDichVu(chuoi_ket_noi),
            BoTaoDichVu.TaoChamCongTrangThaiDichVu(chuoi_ket_noi), nhan_vien_dich_vu,
            BoTaoDichVu.TaoHeThongThamSoDichVu(chuoi_ket_noi)));
        ThemThe("Chấm công tháng", () => new ManHinhChamCongThang(BoTaoDichVu.TaoHangThangChamCongDichVu(chuoi_ket_noi), nhan_vien_dich_vu));
        ThemThe("Bảng lương", () => new ManHinhBangLuong(BoTaoDichVu.TaoBangLuongDichVu(chuoi_ket_noi)));
        ThemThe("Phụ cấp nhân viên", () => new ManHinhPhuCapNhanVien(BoTaoDichVu.TaoNhanVienThamNienPhuCapDichVu(chuoi_ket_noi), nhan_vien_dich_vu));
        ThemThe("Khen thưởng nhân viên", () => new ManHinhKhenThuongNhanVien(BoTaoDichVu.TaoNhanVienKhenThuongDichVu(chuoi_ket_noi), nhan_vien_dich_vu));
        ThemThe("Trạng thái chấm công", () => new ManHinhTrangThaiChamCong(
            BoTaoDichVu.TaoChamCongTrangThaiDichVu(chuoi_ket_noi)));
        ThemThe("Quy định phụ cấp", () => new ManHinhQuyDinhPhuCapThamNien(BoTaoDichVu.TaoThamNienPhuCapQuyDinhDichVu(chuoi_ket_noi)));
        ThemThe("Quy định thưởng", () => new ManHinhQuyDinhThuong(BoTaoDichVu.TaoKhenThuongQuyDinhDichVu(chuoi_ket_noi)));
        ThemThe("Quy định phạt", () => new ManHinhQuyDinhPhat(BoTaoDichVu.TaoQuyDinhPhatDichVu(chuoi_ket_noi)));
        ThemThe("Thông tin phạt", () => new ManHinhThongTinPhat(BoTaoDichVu.TaoThongTinPhatDichVu(chuoi_ket_noi)));
        Controls.Add(_cac_the);
        _cac_the.SelectedIndex = 2;
        _cac_the.DrawItem += VeThe;
        _cac_the.SelectedIndexChanged += (_, _) =>
        {
            _cac_the.Invalidate();
            HienThiDaChonThe();
        };
        Shown += (_, _) => HienThiDaChonThe();
    }

    private void VeThe(object? nguoi_gui, DrawItemEventArgs tham_so)
    {
        bool da_chon = tham_so.Index == _cac_the.SelectedIndex;
        Color mau_nen = da_chon ? Color.FromArgb(22, 128, 96) : Color.FromArgb(44, 85, 119);
        using var co_ve = new SolidBrush(mau_nen);
        tham_so.Graphics.FillRectangle(co_ve, tham_so.Bounds);
        TextRenderer.DrawText(tham_so.Graphics, _cac_the.TabPages[tham_so.Index].Text, _cac_the.Font,
            tham_so.Bounds, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
            | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        if ((tham_so.State & DrawItemState.Focus) != 0)
            ControlPaint.DrawFocusRectangle(tham_so.Graphics, Rectangle.Inflate(tham_so.Bounds, -3, -3), Color.White, mau_nen);
    }

    private void ThemThe(string nhan, Func<Form> tao_man_hinh)
    {
        _cac_the.TabPages.Add(new TabPage(nhan) { Tag = tao_man_hinh, Padding = Padding.Empty });
    }

    private void HienThiDaChonThe()
    {
        if (_cac_the.SelectedTab is not TabPage trang || trang.Controls.Count > 0 || trang.Tag is not Func<Form> tao_man_hinh)
            return;

        // Chỉ tải khi mở tab lần đầu; giữ nội dung đang nhập khi chuyển qua lại.
        Form man_hinh = tao_man_hinh();
        man_hinh.TopLevel = false;
        man_hinh.FormBorderStyle = FormBorderStyle.None;
        man_hinh.Dock = DockStyle.Fill;
        man_hinh.MinimumSize = Size.Empty;
        trang.Controls.Add(man_hinh);
        man_hinh.Show();
    }
}
