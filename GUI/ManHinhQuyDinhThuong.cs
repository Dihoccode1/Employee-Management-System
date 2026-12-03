using BUS;
using DAO;

namespace GUI;

internal sealed class ManHinhQuyDinhThuong : ManHinhLuongCoSo<QuyDinhThuong>
{
    private readonly QuyDinhThuongBUS _dich_vu;
    private readonly TextBox _ten = VanBanONhapCho(100);
    private readonly TextBox _mo_ta = VanBanONhapCho(500);
    private readonly NumericUpDown _toi_thieu_cac_ngay = SoONhap(999.99m);
    private readonly TextBox _cac_dieu_kien = VanBanONhapCho(500);
    private readonly NumericUpDown _so_tien = SoONhap(ToiDaTien);
    private readonly DateTimePicker _hieu_luc_ngay = NgayONhap();

    public ManHinhQuyDinhThuong(QuyDinhThuongBUS dich_vu)
        : base("Quy định thưởng")
    {
        _dich_vu = dich_vu;
        ThemTruong("Tên quy định", _ten);
        ThemTruong("Mô tả", _mo_ta);
        ThemTruong("Ngày công tối thiểu", _toi_thieu_cac_ngay);
        ThemTruong("Điều kiện", _cac_dieu_kien);
        ThemTruong("Mức thưởng", _so_tien);
        ThemTruong("Ngày áp dụng", _hieu_luc_ngay);

        ThemCot(nameof(QuyDinhThuong.Ma), "Mã");
        ThemCot(nameof(QuyDinhThuong.Ten), "Tên");
        ThemCot(nameof(QuyDinhThuong.NgayCongToiThieu), "Ngày công tối thiểu", "N2");
        ThemCot(nameof(QuyDinhThuong.SoTienThuong), "Mức thưởng", "N2");
        ThemCot(nameof(QuyDinhThuong.NgayHieuLuc), "Ngày áp dụng", "dd/MM/yyyy");
        ThemCot(nameof(QuyDinhThuong.DieuKienThuong), "Điều kiện");
        ThemCot(nameof(QuyDinhThuong.MoTa), "Mô tả");
    }

    protected override Task<string> XemMaTiepTheoAsync() => _dich_vu.XemMaTiepTheoAsync();

    protected override async Task TaiCacBanGhiAsync() => DatCacBanGhi(await _dich_vu.LayDanhSachAsync());

    protected override void DienCacDuLieuNhap()
    {
        if (_bang.CurrentRow?.DataBoundItem is not QuyDinhThuong muc)
            return;

        _da_chon_ma = muc.Ma;
        _ten.Text = muc.Ten;
        _mo_ta.Text = muc.MoTa;
        _toi_thieu_cac_ngay.Value = muc.NgayCongToiThieu;
        _cac_dieu_kien.Text = muc.DieuKienThuong;
        _so_tien.Value = muc.SoTienThuong;
        DatNgay(_hieu_luc_ngay, muc.NgayHieuLuc);
    }

    protected override void XoaTrangCacDuLieuNhap()
    {
        _ten.Clear();
        _mo_ta.Clear();
        _toi_thieu_cac_ngay.Value = 0;
        _cac_dieu_kien.Clear();
        _so_tien.Value = 0;
        DatNgay(_hieu_luc_ngay, DateTime.Today);
    }

    protected override Task<string> LuuBanGhiAsync() => _dich_vu.LuuAsync(new QuyDinhThuong
    {
        Ma = _da_chon_ma,
        Ten = _ten.Text,
        MoTa = _mo_ta.Text,
        NgayCongToiThieu = _toi_thieu_cac_ngay.Value,
        DieuKienThuong = _cac_dieu_kien.Text,
        NgayHieuLuc = _hieu_luc_ngay.Value.Date,
        SoTienThuong = _so_tien.Value
    });

    protected override Task XoaBanGhiAsync() => _dich_vu.XoaAsync(_da_chon_ma);
}
