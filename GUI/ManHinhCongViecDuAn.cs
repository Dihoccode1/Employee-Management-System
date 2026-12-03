using System.Collections;
using BUS;
using DAO;

namespace GUI;

public sealed class ManHinhCongViecDuAn : ManHinhThaoTacCoSo
{
    private readonly CongViecDuAnBUS _dich_vu;
    private readonly ChiTietDuAnBUS _cac_chi_tiet;
    private ArrayList _cac_muc = new();
    private BoLocCongViecDuAn? _da_ap_dung_loc;
    private readonly TextBox _loc_ma = new() {PlaceholderText="VD: CVIEC001"}, _loc_ten = new() {PlaceholderText="VD: Kiểm thử"};
    private readonly ComboBox _loc_loai=HoTroLocGiaoDien.TaoDanhSach(), _loc_do_uu_tien=HoTroLocGiaoDien.TaoDanhSach(), _loc_trang_thai=HoTroLocGiaoDien.TaoDanhSach();
    private readonly ComboBox _loc_chi_tiet = LuaChonONhap();
    private readonly TextBox _loc_tien_do_tu = new() { PlaceholderText = "Không giới hạn (0–100)" };
    private readonly TextBox _loc_tien_do_den = new() { PlaceholderText = "Không giới hạn (0–100)" };
    private readonly DateTimePicker _loc_bat_dau_tu = NgayONhap(true), _loc_bat_dau_den = NgayONhap(true);

    private readonly ComboBox _du_an_chi_tiet_ma_o_nhap = LuaChonONhap();
    private readonly TextBox _ten_o_nhap = new() { MaxLength = 200 };
    private readonly TextBox _mo_ta_o_nhap = new() { MaxLength = 2000 };
    private readonly TextBox _loai_o_nhap = new() { MaxLength = 100 };
    private readonly TextBox _do_uu_tien_o_nhap = new() { MaxLength = 50 };
    private readonly DateTimePicker _bat_dau_ngay_o_nhap = NgayONhap(false);
    private readonly DateTimePicker _han_hoan_thanh_o_nhap = NgayONhap(false);
    private readonly DateTimePicker _hoan_thanh_ngay_o_nhap = NgayONhap(true);
    private readonly NumericUpDown _du_kien_gio_o_nhap = SoONhap(99999999.99m);
    private readonly NumericUpDown _hoan_thanh_phan_tram_o_nhap = SoONhap(100);
    private readonly TextBox _trang_thai_o_nhap = new() { MaxLength = 50 };
    private readonly TextBox _ghi_chu_o_nhap = new() { MaxLength = 2000 };

    public ManHinhCongViecDuAn(CongViecDuAnBUS dich_vu, ChiTietDuAnBUS cac_chi_tiet)
        : base("Quản lý công việc", "công việc")
    {
        _dich_vu = dich_vu;
        _cac_chi_tiet = cac_chi_tiet;

        ThemTruong("Chi tiết dự án", _du_an_chi_tiet_ma_o_nhap);
        ThemTruong("Tên", _ten_o_nhap);
        ThemTruong("Mô tả", _mo_ta_o_nhap);
        ThemTruong("Loại công việc", _loai_o_nhap);
        ThemTruong("Mức độ ưu tiên", _do_uu_tien_o_nhap);
        ThemTruong("Ngày bắt đầu", _bat_dau_ngay_o_nhap);
        ThemTruong("Hạn hoàn thành", _han_hoan_thanh_o_nhap);
        ThemTruong("Ngày hoàn thành", _hoan_thanh_ngay_o_nhap);
        ThemTruong("Số giờ dự kiến", _du_kien_gio_o_nhap);
        ThemTruong("Tiến độ (%)", _hoan_thanh_phan_tram_o_nhap);
        ThemTruong("Trạng thái", _trang_thai_o_nhap);
        ThemTruong("Ghi chú", _ghi_chu_o_nhap);

        ThemCot(nameof(CongViecDuAn.Ma), "Mã", null);
        ThemCot(nameof(CongViecDuAn.Ten), "Tên", null);
        ThemCot(nameof(CongViecDuAn.TenDuAn), "Dự án", null);
        ThemCot(nameof(CongViecDuAn.MaChiTietDuAn), "Chi tiết dự án", null);
        ThemCot(nameof(CongViecDuAn.TrangThai), "Trạng thái", null);
        ThemCot(nameof(CongViecDuAn.PhanTramHoanThanh), "Tiến độ (%)", "N2");
        ThemCot(nameof(CongViecDuAn.DoUuTien), "Mức độ ưu tiên", null);
        ThemCot(nameof(CongViecDuAn.NgayBatDau), "Ngày bắt đầu", "dd/MM/yyyy");
        ThemCot(nameof(CongViecDuAn.HanHoanThanh), "Hạn hoàn thành", "dd/MM/yyyy");
        ThemCot(nameof(CongViecDuAn.NgayHoanThanh), "Ngày hoàn thành", "dd/MM/yyyy");
        ThemCot(nameof(CongViecDuAn.GioDuKien), "Số giờ dự kiến", "N2");
        ThemCot(nameof(CongViecDuAn.Loai), "Loại công việc", null);
        ThemCot(nameof(CongViecDuAn.MoTa), "Mô tả", null);
        ThemCot(nameof(CongViecDuAn.GhiChu), "Ghi chú", null);
        _nang_cao_tim_kiem.ThemTruong("Mã công việc:", _loc_ma);
        _nang_cao_tim_kiem.ThemTruong("Tên công việc:", _loc_ten);
        _nang_cao_tim_kiem.ThemTruong("Chi tiết dự án:", _loc_chi_tiet);
        _nang_cao_tim_kiem.ThemTruong("Trạng thái:", _loc_trang_thai);
        _nang_cao_tim_kiem.ThemTruong("Loại công việc:", _loc_loai);
        _nang_cao_tim_kiem.ThemTruong("Mức ưu tiên:", _loc_do_uu_tien);
        _nang_cao_tim_kiem.ThemTruong("Tiến độ từ/đến (%):", KhungTimKiemNangCao.TaoKhoang(_loc_tien_do_tu,_loc_tien_do_den));
        _nang_cao_tim_kiem.ThemTruong("Bắt đầu từ/đến:", KhungTimKiemNangCao.TaoKhoang(_loc_bat_dau_tu,_loc_bat_dau_den));
        _loc_bat_dau_tu.Checked = _loc_bat_dau_den.Checked = false;
    }

    protected override Task<string> XemMaTiepTheoAsync() => _dich_vu.XemMaTiepTheoAsync();

    protected override async Task TaiCacBanGhiAsync()
    {
        var cac_chi_tiet = await _cac_chi_tiet.LayDanhSachAsync();
        var cac_lua_chon = cac_chi_tiet.Select(muc => new MucTraCuu
        {
            Ma = muc.Ma,
            Ten = $"Chi tiết #{muc.Ma} - {muc.TenDuAn}"
        }).ToList();
        LienKetCacLuaChon(_du_an_chi_tiet_ma_o_nhap, cac_lua_chon);
        LienKetTimKiemCacLuaChon(_loc_chi_tiet, cac_lua_chon);
        _cac_muc = new ArrayList(await _dich_vu.LayDanhSachAsync());
        var cac_viec=_cac_muc.Cast<CongViecDuAn>().ToList();
        HoTroLocGiaoDien.Nap(_loc_trang_thai,cac_viec.Select(m=>m.TrangThai));
        HoTroLocGiaoDien.Nap(_loc_loai,cac_viec.Select(m=>m.Loai));
        HoTroLocGiaoDien.Nap(_loc_do_uu_tien,cac_viec.Select(m=>m.DoUuTien));
    }

    protected override void ApDungTimKiem()
    {
        var nguon = _da_ap_dung_loc is null ? _cac_muc : new ArrayList(_dich_vu.TimKiemTheoBoLoc(_cac_muc, _da_ap_dung_loc));
        _bang.DataSource = _dich_vu.TimKiem(nguon, _tim_kiem_o_nhap.Text);
    }

    protected override void DatNangCaoLoc()
    {
        var loc = new BoLocCongViecDuAn
        {
            Ma = _loc_ma.Text,
            Ten = _loc_ten.Text,
            MaChiTietDuAn = LuaChonMa(_loc_chi_tiet),
            Loai = HoTroLocGiaoDien.GiaTri(_loc_loai),
            DoUuTien = HoTroLocGiaoDien.GiaTri(_loc_do_uu_tien),
            TrangThai = HoTroLocGiaoDien.GiaTri(_loc_trang_thai),LuaChonChinhXac=true,
            TienDoTu = KhungTimKiemNangCao.DocSo(_loc_tien_do_tu, "Tiến độ từ"),
            TienDoDen = KhungTimKiemNangCao.DocSo(_loc_tien_do_den, "Tiến độ đến"),
            BatDauTu = TuyChonNgay(_loc_bat_dau_tu),
            BatDauDen = TuyChonNgay(_loc_bat_dau_den),
            KhopBatKy = _nang_cao_tim_kiem.KhopBatKy,
            LoaiTruKetQuaKhop = _nang_cao_tim_kiem.LoaiTruKetQuaKhop
        };
        _ = _dich_vu.TimKiemTheoBoLoc(_cac_muc, loc);
        _da_ap_dung_loc = loc;
    }

    protected override void XoaTrangNangCaoLoc() => _da_ap_dung_loc = null;

    protected override void DienCacDuLieuNhap()
    {
        if (_bang.CurrentRow?.DataBoundItem is not CongViecDuAn muc) return;
        _da_chon_ma = muc.Ma;
        _du_an_chi_tiet_ma_o_nhap.SelectedValue = muc.MaChiTietDuAn;
        _ten_o_nhap.Text = muc.Ten;
        _mo_ta_o_nhap.Text = muc.MoTa;
        _loai_o_nhap.Text = muc.Loai;
        _do_uu_tien_o_nhap.Text = muc.DoUuTien;
        DatNgay(_bat_dau_ngay_o_nhap, muc.NgayBatDau);
        DatNgay(_han_hoan_thanh_o_nhap, muc.HanHoanThanh);
        DatNgay(_hoan_thanh_ngay_o_nhap, muc.NgayHoanThanh);
        _du_kien_gio_o_nhap.Value = muc.GioDuKien;
        _hoan_thanh_phan_tram_o_nhap.Value = muc.PhanTramHoanThanh;
        _trang_thai_o_nhap.Text = muc.TrangThai;
        _ghi_chu_o_nhap.Text = muc.GhiChu;
    }

    protected override void XoaTrangCacDuLieuNhap()
    {
        _du_an_chi_tiet_ma_o_nhap.SelectedIndex = -1;
        _ten_o_nhap.Text = "";
        _mo_ta_o_nhap.Text = "";
        _loai_o_nhap.Text = "";
        _do_uu_tien_o_nhap.Text = "";
        DatNgay(_bat_dau_ngay_o_nhap, DateTime.Today);
        DatNgay(_han_hoan_thanh_o_nhap, DateTime.Today);
        DatNgay(_hoan_thanh_ngay_o_nhap, null);
        _du_kien_gio_o_nhap.Value = 0;
        _hoan_thanh_phan_tram_o_nhap.Value = 0;
        _trang_thai_o_nhap.Text = "Chưa bắt đầu";
        _ghi_chu_o_nhap.Text = "";
    }

    protected override Task<string> LuuBanGhiAsync()
    {
        // GUI đọc ô nhập; BUS chịu trách nhiệm kiểm tra trước khi lưu.
        var muc = new CongViecDuAn
        {
            Ma = _da_chon_ma,
            MaChiTietDuAn = LuaChonMa(_du_an_chi_tiet_ma_o_nhap),
            Ten = _ten_o_nhap.Text,
            MoTa = _mo_ta_o_nhap.Text,
            Loai = _loai_o_nhap.Text,
            DoUuTien = _do_uu_tien_o_nhap.Text,
            NgayBatDau = _bat_dau_ngay_o_nhap.Value.Date,
            HanHoanThanh = _han_hoan_thanh_o_nhap.Value.Date,
            NgayHoanThanh = TuyChonNgay(_hoan_thanh_ngay_o_nhap),
            GioDuKien = _du_kien_gio_o_nhap.Value,
            PhanTramHoanThanh = _hoan_thanh_phan_tram_o_nhap.Value,
            TrangThai = _trang_thai_o_nhap.Text,
            GhiChu = _ghi_chu_o_nhap.Text,
        };
        return _dich_vu.LuuAsync(muc);
    }

    protected override Task XoaBanGhiAsync()
    {
        return _dich_vu.XoaAsync(_da_chon_ma);
    }
}
