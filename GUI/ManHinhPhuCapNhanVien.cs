using BUS;
using DAO;

namespace GUI;

internal sealed class ManHinhPhuCapNhanVien : ManHinhLuongCoSo<PhuCapNhanVien>
{
    private readonly PhuCapNhanVienBUS _dich_vu;
    private readonly TextBox _nhan_vien_ten = KetQuaONhap();
    private readonly ComboBox _quy_dinh = LuaChonONhap();
    private readonly ComboBox _du_an = LuaChonONhap();
    private readonly NumericUpDown _so_tien = SoONhap(ToiDaTien);
    private readonly DateTimePicker _bat_dau_ngay = NgayONhap();
    private readonly DateTimePicker _ket_thuc_ngay = NgayONhap(true);
    private readonly TextBox _ly_do = VanBanONhapCho(500);
    private readonly TextBox _chi_tra_trang_thai = VanBanONhapCho(50);
    private string _nhan_vien_ma = string.Empty;
    private List<QuyDinhPhuCapThamNien> cac_quy_dinh = [];

    public ManHinhPhuCapNhanVien(PhuCapNhanVienBUS dich_vu, NhanVienBUS nhan_vien_dich_vu)
        : base("Phụ cấp nhân viên")
    {
        _dich_vu = dich_vu;
        ThemTruong("Nhân viên", NhanVienTruong(nhan_vien_dich_vu, _nhan_vien_ten, id => _nhan_vien_ma = id));
        ThemTruong("Quy định phụ cấp", _quy_dinh);
        ThemTruong("Dự án", _du_an);
        ThemTruong("Số tiền phụ cấp", _so_tien);
        ThemTruong("Ngày bắt đầu", _bat_dau_ngay);
        ThemTruong("Ngày kết thúc", _ket_thuc_ngay);
        ThemTruong("Lý do", _ly_do);
        ThemTruong("Trạng thái chi trả", _chi_tra_trang_thai);

        ThemCot(nameof(PhuCapNhanVien.Ma), "Mã");
        ThemCot(nameof(PhuCapNhanVien.TenNhanVien), "Nhân viên");
        ThemCot(nameof(PhuCapNhanVien.QuyDinhTen), "Quy định");
        ThemCot(nameof(PhuCapNhanVien.TenDuAn), "Dự án");
        ThemCot(nameof(PhuCapNhanVien.SoTienPhuCap), "Số tiền phụ cấp", "N2");
        ThemCot(nameof(PhuCapNhanVien.NgayBatDau), "Ngày bắt đầu", "dd/MM/yyyy");
        ThemCot(nameof(PhuCapNhanVien.NgayKetThuc), "Ngày kết thúc", "dd/MM/yyyy");
        ThemCot(nameof(PhuCapNhanVien.TrangThaiChiTra), "Trạng thái");
        ThemCot(nameof(PhuCapNhanVien.LyDo), "Lý do");
        ThemNutXemChiTiet(muc=>
        {
            using var chi_tiet=new HopThoaiChiTietKhoanNhanVien(muc,cac_quy_dinh.FirstOrDefault(q=>q.Ma==muc.MaQuyDinhPhuCap));
            chi_tiet.ShowDialog(TopLevelControl ?? this);
        });
    }

    protected override Task<string> XemMaTiepTheoAsync() => _dich_vu.XemMaTiepTheoAsync();

    protected override async Task TaiCacBanGhiAsync()
    {
        cac_quy_dinh = await _dich_vu.LayQuyDinhPhuCapAsync();
        LienKetCacLuaChon(_quy_dinh, cac_quy_dinh.Select(muc => new MucTraCuu { Ma = muc.Ma, Ten = muc.Ten }).ToList());
        LienKetTuyChonDanhSachDuAn(_du_an, await _dich_vu.LayDanhSachDuAnAsync());
        DatCacBanGhi(await _dich_vu.LayDanhSachAsync());
    }

    protected override void DienCacDuLieuNhap()
    {
        if (_bang.CurrentRow?.DataBoundItem is not PhuCapNhanVien muc)
            return;

        _da_chon_ma = muc.Ma;
        _nhan_vien_ma = muc.MaNhanVien;
        _nhan_vien_ten.Text = muc.TenNhanVien;
        _quy_dinh.SelectedValue = muc.MaQuyDinhPhuCap;
        _du_an.SelectedValue = muc.MaDuAn ?? string.Empty;
        _so_tien.Value = muc.SoTienPhuCap;
        DatNgay(_bat_dau_ngay, muc.NgayBatDau);
        DatNgay(_ket_thuc_ngay, muc.NgayKetThuc);
        _ly_do.Text = muc.LyDo;
        _chi_tra_trang_thai.Text = muc.TrangThaiChiTra;
    }

    protected override void XoaTrangCacDuLieuNhap()
    {
        _nhan_vien_ma = string.Empty;
        _nhan_vien_ten.Clear();
        _quy_dinh.SelectedIndex = -1;
        _du_an.SelectedValue = string.Empty;
        _so_tien.Value = 0;
        DatNgay(_bat_dau_ngay, DateTime.Today);
        DatNgay(_ket_thuc_ngay, null);
        _ly_do.Clear();
        _chi_tra_trang_thai.Text = "Chờ chi trả";
    }

    protected override Task<string> LuuBanGhiAsync()
    {
        string du_an_ma = LuaChonMa(_du_an);
        var phu_cap = new PhuCapNhanVien
        {
            Ma = _da_chon_ma,
            MaNhanVien = _nhan_vien_ma,
            MaQuyDinhPhuCap = LuaChonMa(_quy_dinh),
            MaDuAn = string.IsNullOrEmpty(du_an_ma) ? null : du_an_ma,
            SoTienPhuCap = _so_tien.Value,
            NgayBatDau = _bat_dau_ngay.Value.Date,
            NgayKetThuc = TuyChonNgay(_ket_thuc_ngay),
            LyDo = _ly_do.Text,
            TrangThaiChiTra = _chi_tra_trang_thai.Text
        };
        return string.IsNullOrEmpty(_da_chon_ma) ? _dich_vu.ThemAsync(phu_cap) : _dich_vu.SuaAsync(phu_cap);
    }

    protected override Task XoaBanGhiAsync() => _dich_vu.XoaAsync(_da_chon_ma);
}
