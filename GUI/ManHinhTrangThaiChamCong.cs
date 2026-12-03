using System.Collections;
using BUS;
using DAO;

namespace GUI;

// GUI riêng của trạng thái chấm công: chỉ nhận dữ liệu và gọi BUS.
public sealed class ManHinhTrangThaiChamCong : ManHinhThaoTacCoSo
{
    private readonly TrangThaiChamCongBUS _dich_vu;
    private readonly TextBox _trang_thai_ten = new() { MaxLength = 50 };
    private readonly TextBox _mo_ta = new() { MaxLength = 500 };
    private ArrayList _cac_ban_ghi = [];
    private BoLocTrangThaiChamCong? _da_ap_dung_loc;
    private readonly TextBox _loc_ma = new() {PlaceholderText="VD: TTCC001"}, _loc_mo_ta = new() {PlaceholderText="VD: nghỉ phép"};
    private readonly ComboBox _loc_ten=HoTroLocGiaoDien.TaoDanhSach();

    public ManHinhTrangThaiChamCong(TrangThaiChamCongBUS dich_vu)
        : base("Trạng thái chấm công", "trạng thái chấm công")
    {
        _dich_vu = dich_vu;
        _nang_cao_tim_kiem.GoiYVanBan = "Tìm kiếm nâng cao";
        ThemTruong("Tên trạng thái", _trang_thai_ten);
        ThemTruong("Mô tả", _mo_ta);
        ThemCot(nameof(TrangThaiChamCong.Ma), "Mã trạng thái");
        ThemCot(nameof(TrangThaiChamCong.ChamCongTrangThai), "Trạng thái");
        ThemCot(nameof(TrangThaiChamCong.MoTa), "Mô tả");
        _nang_cao_tim_kiem.ThemTruong("Mã trạng thái:", _loc_ma);
        _nang_cao_tim_kiem.ThemTruong("Tên trạng thái:", _loc_ten);
        _nang_cao_tim_kiem.ThemTruong("Mô tả:", _loc_mo_ta);
    }

    protected override Task<string> XemMaTiepTheoAsync() => _dich_vu.XemMaTiepTheoAsync();

    protected override async Task TaiCacBanGhiAsync()
    {
        _cac_ban_ghi = new ArrayList(await _dich_vu.LayDanhSachAsync());
        HoTroLocGiaoDien.Nap(_loc_ten,_cac_ban_ghi.Cast<TrangThaiChamCong>().Select(m=>m.ChamCongTrangThai));
    }

    protected override void ApDungTimKiem()
    {
        var nguon = _da_ap_dung_loc is null ? _cac_ban_ghi : new ArrayList(_dich_vu.TimKiemTheoBoLoc(_cac_ban_ghi, _da_ap_dung_loc));
        _bang.DataSource = _dich_vu.TimKiem(nguon, _tim_kiem_o_nhap.Text);
    }

    protected override void DatNangCaoLoc()
    {
        var loc = new BoLocTrangThaiChamCong
        {
            Ma = _loc_ma.Text,
            Ten = HoTroLocGiaoDien.GiaTri(_loc_ten),LuaChonChinhXac=true,
            MoTa = _loc_mo_ta.Text,
            KhopBatKy = _nang_cao_tim_kiem.KhopBatKy,
            LoaiTruKetQuaKhop = _nang_cao_tim_kiem.LoaiTruKetQuaKhop
        };
        _ = _dich_vu.TimKiemTheoBoLoc(_cac_ban_ghi, loc);
        _da_ap_dung_loc = loc;
    }

    protected override void XoaTrangNangCaoLoc() => _da_ap_dung_loc = null;

    protected override void DienCacDuLieuNhap()
    {
        if (_bang.CurrentRow?.DataBoundItem is not TrangThaiChamCong muc)
            return;

        _da_chon_ma = muc.Ma;
        _trang_thai_ten.Text = muc.ChamCongTrangThai;
        _mo_ta.Text = muc.MoTa;
    }

    protected override void XoaTrangCacDuLieuNhap()
    {
        _trang_thai_ten.Clear();
        _mo_ta.Clear();
    }

    protected override Task<string> LuuBanGhiAsync() => _dich_vu.LuuAsync(new TrangThaiChamCong
    {
        Ma = _da_chon_ma,
        ChamCongTrangThai = _trang_thai_ten.Text,
        MoTa = _mo_ta.Text
    });

    protected override Task XoaBanGhiAsync() => _dich_vu.XoaAsync(_da_chon_ma);
}
