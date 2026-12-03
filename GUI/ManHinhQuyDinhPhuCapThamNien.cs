using BUS;
using DAO;

namespace GUI;

internal sealed class ManHinhQuyDinhPhuCapThamNien : ManHinhLuongCoSo<QuyDinhPhuCapThamNien>
{
    private readonly QuyDinhPhuCapThamNienBUS _dich_vu;
    private readonly TextBox _ten = VanBanONhapCho(100);
    private readonly TextBox _mo_ta = VanBanONhapCho(500);
    private readonly NumericUpDown _toi_thieu_cac_ngay = SoONhap(999.99m);
    private readonly TextBox _cac_dieu_kien = VanBanONhapCho(500);
    private readonly NumericUpDown _so_tien = SoONhap(ToiDaTien);

    public ManHinhQuyDinhPhuCapThamNien(QuyDinhPhuCapThamNienBUS dich_vu)
        : base("Quy định phụ cấp")
    {
        _dich_vu = dich_vu;
        ThemTruong("Tên quy định", _ten);
        ThemTruong("Mô tả", _mo_ta);
        ThemTruong("Ngày công tối thiểu", _toi_thieu_cac_ngay);
        ThemTruong("Điều kiện", _cac_dieu_kien);
        ThemTruong("Mức phụ cấp", _so_tien);

        ThemCot(nameof(QuyDinhPhuCapThamNien.Ma), "Mã");
        ThemCot(nameof(QuyDinhPhuCapThamNien.Ten), "Tên");
        ThemCot(nameof(QuyDinhPhuCapThamNien.NgayCongToiThieu), "Ngày công tối thiểu", "N2");
        ThemCot(nameof(QuyDinhPhuCapThamNien.SoTienPhuCap), "Mức phụ cấp", "N2");
        ThemCot(nameof(QuyDinhPhuCapThamNien.DieuKienHuong), "Điều kiện");
        ThemCot(nameof(QuyDinhPhuCapThamNien.MoTa), "Mô tả");
    }

    protected override Task<string> XemMaTiepTheoAsync() => _dich_vu.XemMaTiepTheoAsync();

    protected override async Task TaiCacBanGhiAsync() => DatCacBanGhi(await _dich_vu.LayDanhSachAsync());

    protected override void DienCacDuLieuNhap()
    {
        if (_bang.CurrentRow?.DataBoundItem is not QuyDinhPhuCapThamNien muc)
            return;

        _da_chon_ma = muc.Ma;
        _ten.Text = muc.Ten;
        _mo_ta.Text = muc.MoTa;
        _toi_thieu_cac_ngay.Value = muc.NgayCongToiThieu;
        _cac_dieu_kien.Text = muc.DieuKienHuong;
        _so_tien.Value = muc.SoTienPhuCap;
    }

    protected override void XoaTrangCacDuLieuNhap()
    {
        _ten.Clear();
        _mo_ta.Clear();
        _toi_thieu_cac_ngay.Value = 0;
        _cac_dieu_kien.Clear();
        _so_tien.Value = 0;
    }

    protected override Task<string> LuuBanGhiAsync() => _dich_vu.LuuAsync(new QuyDinhPhuCapThamNien
    {
        Ma = _da_chon_ma,
        Ten = _ten.Text,
        MoTa = _mo_ta.Text,
        NgayCongToiThieu = _toi_thieu_cac_ngay.Value,
        DieuKienHuong = _cac_dieu_kien.Text,
        SoTienPhuCap = _so_tien.Value
    });

    protected override Task XoaBanGhiAsync() => _dich_vu.XoaAsync(_da_chon_ma);
}
