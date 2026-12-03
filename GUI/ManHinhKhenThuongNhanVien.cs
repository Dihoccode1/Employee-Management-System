using BUS;
using DAO;

namespace GUI;

internal sealed class ManHinhKhenThuongNhanVien : ManHinhLuongCoSo<KhenThuongNhanVien>
{
    private readonly KhenThuongNhanVienBUS _dich_vu;
    private readonly TextBox _nhan_vien_ten = KetQuaONhap();
    private readonly ComboBox _quy_dinh = LuaChonONhap();
    private readonly ComboBox _du_an = LuaChonONhap();
    private readonly NumericUpDown _so_tien = SoONhap(ToiDaTien);
    private readonly DateTimePicker _bat_dau_ngay = NgayONhap();
    private readonly TextBox _ly_do = VanBanONhapCho(500);
    private readonly TextBox _chi_tra_trang_thai = VanBanONhapCho(50);
    private string _nhan_vien_ma = string.Empty;
    private List<QuyDinhThuong> cac_quy_dinh = [];

    public ManHinhKhenThuongNhanVien(KhenThuongNhanVienBUS dich_vu, NhanVienBUS nhan_vien_dich_vu)
        : base("Khen thưởng nhân viên")
    {
        _dich_vu = dich_vu;
        ThemTruong("Nhân viên", NhanVienTruong(nhan_vien_dich_vu, _nhan_vien_ten, id => _nhan_vien_ma = id));
        ThemTruong("Quy định thưởng", _quy_dinh);
        ThemTruong("Dự án", _du_an);
        ThemTruong("Số tiền thưởng", _so_tien);
        ThemTruong("Ngày thưởng", _bat_dau_ngay);
        ThemTruong("Lý do", _ly_do);
        ThemTruong("Trạng thái chi trả", _chi_tra_trang_thai);

        ThemCot(nameof(KhenThuongNhanVien.Ma), "Mã");
        ThemCot(nameof(KhenThuongNhanVien.TenNhanVien), "Nhân viên");
        ThemCot(nameof(KhenThuongNhanVien.QuyDinhTen), "Quy định");
        ThemCot(nameof(KhenThuongNhanVien.TenDuAn), "Dự án");
        ThemCot(nameof(KhenThuongNhanVien.SoTienThuong), "Số tiền thưởng", "N2");
        ThemCot(nameof(KhenThuongNhanVien.NgayThuong), "Ngày thưởng", "dd/MM/yyyy");
        ThemCot(nameof(KhenThuongNhanVien.TrangThaiChiTra), "Trạng thái");
        ThemCot(nameof(KhenThuongNhanVien.LyDo), "Lý do");
        ThemNutXemChiTiet(muc=>
        {
            using var chi_tiet=new HopThoaiChiTietKhoanNhanVien(muc,cac_quy_dinh.FirstOrDefault(q=>q.Ma==muc.MaQuyDinhThuong));
            chi_tiet.ShowDialog(TopLevelControl ?? this);
        });
    }

    protected override Task<string> XemMaTiepTheoAsync() => _dich_vu.XemMaTiepTheoAsync();

    protected override async Task TaiCacBanGhiAsync()
    {
        cac_quy_dinh = await _dich_vu.LayQuyDinhThuongAsync();
        LienKetCacLuaChon(_quy_dinh, cac_quy_dinh.Select(muc => new MucTraCuu { Ma = muc.Ma, Ten = muc.Ten }).ToList());
        LienKetTuyChonDanhSachDuAn(_du_an, await _dich_vu.LayDanhSachDuAnAsync());
        DatCacBanGhi(await _dich_vu.LayDanhSachAsync());
    }

    protected override void DienCacDuLieuNhap()
    {
        if (_bang.CurrentRow?.DataBoundItem is not KhenThuongNhanVien muc)
            return;

        _da_chon_ma = muc.Ma;
        _nhan_vien_ma = muc.MaNhanVien;
        _nhan_vien_ten.Text = muc.TenNhanVien;
        _quy_dinh.SelectedValue = muc.MaQuyDinhThuong;
        _du_an.SelectedValue = muc.MaDuAn ?? string.Empty;
        _so_tien.Value = muc.SoTienThuong;
        DatNgay(_bat_dau_ngay, muc.NgayThuong);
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
        _ly_do.Clear();
        _chi_tra_trang_thai.Text = "Chờ chi trả";
    }

    protected override Task<string> LuuBanGhiAsync()
    {
        string du_an_ma = LuaChonMa(_du_an);
        var khen_thuong = new KhenThuongNhanVien
        {
            Ma = _da_chon_ma,
            MaNhanVien = _nhan_vien_ma,
            MaQuyDinhThuong = LuaChonMa(_quy_dinh),
            MaDuAn = string.IsNullOrEmpty(du_an_ma) ? null : du_an_ma,
            SoTienThuong = _so_tien.Value,
            NgayThuong = _bat_dau_ngay.Value.Date,
            LyDo = _ly_do.Text,
            TrangThaiChiTra = _chi_tra_trang_thai.Text
        };
        return string.IsNullOrEmpty(_da_chon_ma) ? _dich_vu.ThemAsync(khen_thuong) : _dich_vu.SuaAsync(khen_thuong);
    }

    protected override Task XoaBanGhiAsync() => _dich_vu.XoaAsync(_da_chon_ma);
}
