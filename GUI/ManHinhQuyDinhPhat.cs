using BUS;
using DAO;

namespace GUI;

internal sealed class ManHinhQuyDinhPhat : ManHinhLuongCoSo<QuyDinhPhat>
{
    private readonly QuyDinhPhatBUS dich_vu;
    private readonly TextBox ten = VanBanONhapCho(100);
    private readonly TextBox mo_ta = VanBanONhapCho(500);
    private readonly NumericUpDown so_tien = SoONhap(ToiDaTien);
    private readonly DateTimePicker ngay = NgayONhap();
    public ManHinhQuyDinhPhat(QuyDinhPhatBUS dich_vu)
        : base("Quy định phạt")
    {
        this.dich_vu = dich_vu;
        ThemTruong("Tên quy định", ten); ThemTruong("Lý do / mô tả", mo_ta);
        ThemTruong("Mức phạt", so_tien); ThemTruong("Ngày áp dụng", ngay);
        ThemCot(nameof(QuyDinhPhat.Ma), "Mã"); ThemCot(nameof(QuyDinhPhat.Ten), "Tên quy định");
        ThemCot(nameof(QuyDinhPhat.SoTienPhat), "Mức phạt", "N2");
        ThemCot(nameof(QuyDinhPhat.NgayHieuLuc), "Ngày áp dụng", "dd/MM/yyyy");
        ThemCot(nameof(QuyDinhPhat.MoTa), "Lý do / mô tả");
    }
    protected override Task<string> XemMaTiepTheoAsync() => dich_vu.XemMaTiepTheoAsync();
    protected override async Task TaiCacBanGhiAsync() => DatCacBanGhi(await dich_vu.LayDanhSachAsync());
    protected override void DienCacDuLieuNhap()
    {
        if (_bang.CurrentRow?.DataBoundItem is not QuyDinhPhat q) return;
        _da_chon_ma = q.Ma; ten.Text = q.Ten; mo_ta.Text = q.MoTa;
        so_tien.Value = q.SoTienPhat; DatNgay(ngay, q.NgayHieuLuc);
    }
    protected override void XoaTrangCacDuLieuNhap()
    {
        ten.Clear(); mo_ta.Clear(); so_tien.Value = 0; DatNgay(ngay, DateTime.Today);
    }
    protected override Task<string> LuuBanGhiAsync() => dich_vu.LuuAsync(new()
    {
        Ma = _da_chon_ma, Ten = ten.Text, MoTa = mo_ta.Text,
        SoTienPhat = so_tien.Value, NgayHieuLuc = ngay.Value.Date
    });
    protected override Task XoaBanGhiAsync() => dich_vu.XoaAsync(_da_chon_ma);
}
