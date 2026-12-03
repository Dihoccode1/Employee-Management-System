using System.Collections;
using BUS;
using DAO;

namespace GUI;

public sealed class ManHinhPhanCong : ManHinhThaoTacCoSo
{
    private readonly PhanCongBUS _dich_vu;
    private readonly CongViecDuAnBUS _cac_cong_viec;
    private readonly TraCuuDuAnBUS _cac_muc_tra_cuu;
    private readonly NhanVienBUS? _nhan_vien_dich_vu;
    private ArrayList _cac_muc = new();
    private BoLocPhanCong? _da_ap_dung_loc;
    private readonly TextBox _loc_ma = new() {PlaceholderText="VD: PC001"};
    private readonly ComboBox _loc_trang_thai = HoTroLocGiaoDien.TaoDanhSach();
    private readonly ComboBox _loc_cong_viec = LuaChonONhap(), _loc_nhan_vien = LuaChonONhap();
    private readonly TextBox _loc_tien_do_tu = new() { PlaceholderText = "Không giới hạn (0–100)" };
    private readonly TextBox _loc_tien_do_den = new() { PlaceholderText = "Không giới hạn (0–100)" };
    private readonly TextBox _loc_diem_tu = new() { PlaceholderText = "Không giới hạn (0–100)" };
    private readonly TextBox _loc_diem_den = new() { PlaceholderText = "Không giới hạn (0–100)" };
    private readonly DateTimePicker _loc_duoc_giao_tu = NgayONhap(true), _loc_duoc_giao_den = NgayONhap(true);

    private readonly ComboBox _cong_viec_ma_o_nhap = LuaChonONhap();
    private readonly ComboBox _nhan_vien_ma_o_nhap = LuaChonONhap();
    private readonly DateTimePicker _duoc_giao_ngay_o_nhap = NgayONhap(false);
    private readonly DateTimePicker _bat_dau_ngay_o_nhap = NgayONhap(false);
    private readonly DateTimePicker _han_hoan_thanh_o_nhap = NgayONhap(false);
    private readonly DateTimePicker _hoan_thanh_ngay_o_nhap = NgayONhap(true);
    private readonly NumericUpDown _hoan_thanh_phan_tram_o_nhap = SoONhap(100);
    private readonly NumericUpDown _dong_gop_diem_o_nhap = SoONhap(100);
    private readonly TextBox _trang_thai_o_nhap = new() { MaxLength = 50 };
    private readonly TextBox _ghi_chu_o_nhap = new() { MaxLength = 2000 };

    public ManHinhPhanCong(
        PhanCongBUS dich_vu,
        CongViecDuAnBUS cac_cong_viec,
        TraCuuDuAnBUS cac_muc_tra_cuu,
        NhanVienBUS? nhan_vien_dich_vu = null)
        : base("Quản lý phân công", "phân công")
    {
        _dich_vu = dich_vu;
        _cac_cong_viec = cac_cong_viec;
        _cac_muc_tra_cuu = cac_muc_tra_cuu;
        _nhan_vien_dich_vu = nhan_vien_dich_vu;

        ThemTruong("Công việc", _cong_viec_ma_o_nhap);
        if (_nhan_vien_dich_vu is not null)
            ThemTruongVoiTraCuu("Nhân viên", _nhan_vien_ma_o_nhap, async (_, _) => await ThucHienAsync(TraCuuNhanVienAsync));
        else
            ThemTruong("Nhân viên", _nhan_vien_ma_o_nhap);
        ThemTruong("Ngày phân công", _duoc_giao_ngay_o_nhap);
        ThemTruong("Ngày bắt đầu", _bat_dau_ngay_o_nhap);
        ThemTruong("Hạn hoàn thành", _han_hoan_thanh_o_nhap);
        ThemTruong("Ngày hoàn thành", _hoan_thanh_ngay_o_nhap);
        ThemTruong("Tiến độ (%)", _hoan_thanh_phan_tram_o_nhap);
        ThemTruong("Điểm đóng góp (0-100)", _dong_gop_diem_o_nhap);
        ThemTruong("Trạng thái", _trang_thai_o_nhap);
        ThemTruong("Ghi chú", _ghi_chu_o_nhap);

        ThemCot(nameof(PhanCong.Ma), "Mã", null);
        ThemCot(nameof(PhanCong.TenCongViec), "Công việc", null);
        ThemCot(nameof(PhanCong.MaNhanVien), "Mã NV", null);
        ThemCot(nameof(PhanCong.TenNhanVien), "Nhân viên", null);
        ThemCot(nameof(PhanCong.TenDuAn), "Dự án", null);
        ThemCot(nameof(PhanCong.PhanTramHoanThanh), "Tiến độ (%)", "N2");
        ThemCot(nameof(PhanCong.DiemDongGop), "Điểm đóng góp", "N2");
        ThemCot(nameof(PhanCong.TrangThai), "Trạng thái", null);
        ThemCot(nameof(PhanCong.NgayPhanCong), "Ngày phân công", "dd/MM/yyyy");
        ThemCot(nameof(PhanCong.NgayBatDau), "Ngày bắt đầu", "dd/MM/yyyy");
        ThemCot(nameof(PhanCong.HanHoanThanh), "Hạn hoàn thành", "dd/MM/yyyy");
        ThemCot(nameof(PhanCong.NgayHoanThanh), "Ngày hoàn thành", "dd/MM/yyyy");
        ThemCot(nameof(PhanCong.GhiChu), "Ghi chú", null);
        _nang_cao_tim_kiem.ThemTruong("Mã phân công:", _loc_ma);
        _nang_cao_tim_kiem.ThemTruong("Trạng thái:", _loc_trang_thai);
        _nang_cao_tim_kiem.ThemTruong("Công việc:", _loc_cong_viec);
        _nang_cao_tim_kiem.ThemTruong("Nhân viên:", _loc_nhan_vien);
        _nang_cao_tim_kiem.ThemTruong("Tiến độ từ/đến (%):", KhungTimKiemNangCao.TaoKhoang(_loc_tien_do_tu,_loc_tien_do_den));
        _nang_cao_tim_kiem.ThemTruong("Điểm từ/đến:", KhungTimKiemNangCao.TaoKhoang(_loc_diem_tu,_loc_diem_den));
        _nang_cao_tim_kiem.ThemTruong("Phân công từ/đến:", KhungTimKiemNangCao.TaoKhoang(_loc_duoc_giao_tu,_loc_duoc_giao_den));
        _loc_duoc_giao_tu.Checked = _loc_duoc_giao_den.Checked = false;
    }

    private async Task TraCuuNhanVienAsync()
    {
        if (_nhan_vien_dich_vu is null)
            return;

        try
        {
            List<NhanVien> danh_sach_nhan_vien = await _nhan_vien_dich_vu.LayDanhSachAsync();
            using var hop_thoai = new ManHinhChonNhanVien(_nhan_vien_dich_vu, danh_sach_nhan_vien);
            if (hop_thoai.ShowDialog(this) != DialogResult.OK)
                return;

            NhanVien? da_chon = ManHinhChonNhanVien.LayLuaChon();
            if (da_chon is not null)
                _nhan_vien_ma_o_nhap.SelectedValue = da_chon.Ma;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Lỗi tra cứu nhân viên", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    protected override Task<string> XemMaTiepTheoAsync() => _dich_vu.XemMaTiepTheoAsync();

    protected override async Task TaiCacBanGhiAsync()
    {
        var cac_cong_viec = await _cac_cong_viec.LayDanhSachAsync();
        var cac_lua_chon = cac_cong_viec.Select(muc => new MucTraCuu
        {
            Ma = muc.Ma,
            Ten = $"#{muc.Ma} - {muc.Ten} ({muc.TenDuAn})"
        }).ToList();
        LienKetCacLuaChon(_cong_viec_ma_o_nhap, cac_lua_chon);
        LienKetTimKiemCacLuaChon(_loc_cong_viec, cac_lua_chon);
        var danh_sach_nhan_vien = await _cac_muc_tra_cuu.LayNhanVienAsync();
        LienKetCacLuaChon(_nhan_vien_ma_o_nhap, danh_sach_nhan_vien);
        LienKetTimKiemCacLuaChon(_loc_nhan_vien, danh_sach_nhan_vien);
        _cac_muc = new ArrayList(await _dich_vu.LayDanhSachAsync());
        HoTroLocGiaoDien.Nap(_loc_trang_thai,_cac_muc.Cast<PhanCong>().Select(m=>m.TrangThai));
    }

    protected override void ApDungTimKiem()
    {
        var nguon = _da_ap_dung_loc is null ? _cac_muc : new ArrayList(_dich_vu.TimKiemTheoBoLoc(_cac_muc, _da_ap_dung_loc));
        _bang.DataSource = _dich_vu.TimKiem(nguon, _tim_kiem_o_nhap.Text);
    }

    protected override void DatNangCaoLoc()
    {
        var loc = new BoLocPhanCong
        {
            Ma = _loc_ma.Text,
            CongViecMa = LuaChonMa(_loc_cong_viec),
            MaNhanVien = LuaChonMa(_loc_nhan_vien),
            TrangThai = HoTroLocGiaoDien.GiaTri(_loc_trang_thai),LuaChonChinhXac=true,
            TienDoTu = KhungTimKiemNangCao.DocSo(_loc_tien_do_tu, "Tiến độ từ"),
            TienDoDen = KhungTimKiemNangCao.DocSo(_loc_tien_do_den, "Tiến độ đến"),
            DiemTu = KhungTimKiemNangCao.DocSo(_loc_diem_tu, "Điểm từ"),
            DiemDen = KhungTimKiemNangCao.DocSo(_loc_diem_den, "Điểm đến"),
            DuocGiaoTu = TuyChonNgay(_loc_duoc_giao_tu),
            DuocGiaoDen = TuyChonNgay(_loc_duoc_giao_den),
            KhopBatKy = _nang_cao_tim_kiem.KhopBatKy,
            LoaiTruKetQuaKhop = _nang_cao_tim_kiem.LoaiTruKetQuaKhop
        };
        _ = _dich_vu.TimKiemTheoBoLoc(_cac_muc, loc);
        _da_ap_dung_loc = loc;
    }

    protected override void XoaTrangNangCaoLoc() => _da_ap_dung_loc = null;

    protected override void DienCacDuLieuNhap()
    {
        if (_bang.CurrentRow?.DataBoundItem is not PhanCong muc) return;
        _da_chon_ma = muc.Ma;
        _cong_viec_ma_o_nhap.SelectedValue = muc.CongViecMa;
        _nhan_vien_ma_o_nhap.SelectedValue = muc.MaNhanVien;
        DatNgay(_duoc_giao_ngay_o_nhap, muc.NgayPhanCong);
        DatNgay(_bat_dau_ngay_o_nhap, muc.NgayBatDau);
        DatNgay(_han_hoan_thanh_o_nhap, muc.HanHoanThanh);
        DatNgay(_hoan_thanh_ngay_o_nhap, muc.NgayHoanThanh);
        _hoan_thanh_phan_tram_o_nhap.Value = muc.PhanTramHoanThanh;
        _dong_gop_diem_o_nhap.Value = muc.DiemDongGop;
        _trang_thai_o_nhap.Text = muc.TrangThai;
        _ghi_chu_o_nhap.Text = muc.GhiChu;
    }

    protected override void XoaTrangCacDuLieuNhap()
    {
        _cong_viec_ma_o_nhap.SelectedIndex = -1;
        _nhan_vien_ma_o_nhap.SelectedIndex = -1;
        DatNgay(_duoc_giao_ngay_o_nhap, DateTime.Today);
        DatNgay(_bat_dau_ngay_o_nhap, DateTime.Today);
        DatNgay(_han_hoan_thanh_o_nhap, DateTime.Today);
        DatNgay(_hoan_thanh_ngay_o_nhap, null);
        _hoan_thanh_phan_tram_o_nhap.Value = 0;
        _dong_gop_diem_o_nhap.Value = 0;
        _trang_thai_o_nhap.Text = "Chưa bắt đầu";
        _ghi_chu_o_nhap.Text = "";
    }

    protected override Task<string> LuuBanGhiAsync()
    {
        // GUI đọc ô nhập; BUS chịu trách nhiệm kiểm tra trước khi lưu.
        var muc = new PhanCong
        {
            Ma = _da_chon_ma,
            CongViecMa = LuaChonMa(_cong_viec_ma_o_nhap),
            MaNhanVien = LuaChonMa(_nhan_vien_ma_o_nhap),
            NgayPhanCong = _duoc_giao_ngay_o_nhap.Value.Date,
            NgayBatDau = _bat_dau_ngay_o_nhap.Value.Date,
            HanHoanThanh = _han_hoan_thanh_o_nhap.Value.Date,
            NgayHoanThanh = TuyChonNgay(_hoan_thanh_ngay_o_nhap),
            PhanTramHoanThanh = _hoan_thanh_phan_tram_o_nhap.Value,
            DiemDongGop = _dong_gop_diem_o_nhap.Value,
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
