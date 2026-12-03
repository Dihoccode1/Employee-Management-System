using System.Globalization;
using System.Text.RegularExpressions;
using BUS;
using DAO;

namespace GUI;

internal sealed partial class ManHinhBangLuong
{
    private readonly TextBox loc_tu_khoa = new() { PlaceholderText = "Mã lương, tên, mã công hoặc lý do...", Name = "LocTuKhoa" };
    private readonly TextBox loc_ma_nv = new() { PlaceholderText = "Mã hoặc một phần mã NV", Name = "LocMaNhanVien" };
    private readonly ComboBox loc_ly_do = LuaChonONhap();
    private readonly TextBox loc_nam = new() { PlaceholderText = "Tất cả năm", MaxLength = 4, Name = "LocNam" };
    private readonly ComboBox loc_thang = LuaChonONhap();
    private readonly ComboBox loc_quy = LuaChonONhap();
    private readonly ComboBox loc_trang_thai = LuaChonONhap();
    private readonly ComboBox loc_co_phat = LuaChonONhap();
    private readonly TextBox loc_phat_tu = new() { PlaceholderText = "Từ", Name = "LocPhatTu" };
    private readonly TextBox loc_phat_den = new() { PlaceholderText = "Đến", Name = "LocPhatDen" };
    private readonly TextBox loc_luong_tu = new() { PlaceholderText = "Từ", Name = "LocLuongTu" };
    private readonly TextBox loc_luong_den = new() { PlaceholderText = "Đến", Name = "LocLuongDen" };
    private BoLocBangLuong loc_bang_luong = new();

    private void KhoiTaoLocBangLuong()
    {
        void Chon(ComboBox o, string ten, List<MucTraCuu> ds)
        {
            o.Name = ten;
            o.BindingContext = new BindingContext();
            LienKetCacLuaChon(o, ds); o.SelectedIndex = 0;
        }
        Chon(loc_thang, "LocThang", [new() { Ma = "", Ten = "Tất cả tháng" },
            .. Enumerable.Range(1,12).Select(n => new MucTraCuu { Ma = n.ToString(), Ten = "Tháng " + n })]);
        Chon(loc_quy, "LocQuy", [new() { Ma = "", Ten = "Tất cả quý" },
            .. Enumerable.Range(1,4).Select(n => new MucTraCuu { Ma = n.ToString(), Ten = "Quý " + n })]);
        Chon(loc_trang_thai, "LocTrangThai", [new() { Ma = "", Ten = "Tất cả trạng thái" }]);
        Chon(loc_ly_do, "LocLyDoPhat", [new() { Ma = "", Ten = "Tất cả lý do" }]);
        loc_ly_do.DropDownWidth = 460;
        Chon(loc_co_phat, "LocCoPhat", [new() { Ma = "", Ten = "Tất cả" }, new() { Ma = "co", Ten = "Có tiền phạt" }, new() { Ma = "khong", Ten = "Không phạt" }]);
        _nang_cao_tim_kiem.GoiYVanBan = "Tìm kiếm nâng cao";
        _nang_cao_tim_kiem.ThemTruong("Từ khóa:",loc_tu_khoa);
        _nang_cao_tim_kiem.ThemTruong("Trạng thái:",loc_trang_thai);
        _nang_cao_tim_kiem.ThemTruong("Tháng:",loc_thang);
        _nang_cao_tim_kiem.ThemTruong("Năm:",loc_nam);
        _nang_cao_tim_kiem.ThemTruong("Quý:",loc_quy);
        _nang_cao_tim_kiem.ThemTruong("Tình trạng phạt:",loc_co_phat);
        _nang_cao_tim_kiem.ThemTruong("Mã nhân viên:",loc_ma_nv);
        _nang_cao_tim_kiem.ThemTruong("Lý do phạt:",loc_ly_do);
        _nang_cao_tim_kiem.ThemTruong("Tiền phạt từ/đến:", TaoKhoangLoc(loc_phat_tu,loc_phat_den,"KhoangTienPhat"));
        _nang_cao_tim_kiem.ThemTruong("Thực nhận từ/đến:", TaoKhoangLoc(loc_luong_tu,loc_luong_den,"KhoangLuongThucNhan"));
    }

    private static Control TaoKhoangLoc(TextBox tu, TextBox den, string ten)
    {
        var khoang = new TableLayoutPanel { ColumnCount = 3, RowCount = 1, Margin = Padding.Empty, Name = ten };
        khoang.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        khoang.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,24));
        khoang.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        tu.Dock = den.Dock = DockStyle.Fill;
        tu.Margin = den.Margin = Padding.Empty;
        khoang.Controls.Add(tu,0,0);
        khoang.Controls.Add(new Label { Text = "–", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter },1,0);
        khoang.Controls.Add(den,2,0);
        return khoang;
    }

    private void NapTrangThaiLoc(List<BangLuong> cac_bang_luong)
    {
        string da_chon = LuaChonMa(loc_trang_thai);
        var cac_ten = cac_bang_luong.Select(b => b.TrangThai.Trim()).Where(t => t.Length > 0)
            .Append(da_chon).Where(t => t.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).Order().ToList();
        LienKetCacLuaChon(loc_trang_thai, [new() { Ma = "", Ten = "Tất cả trạng thái" },
            .. cac_ten.Select(t => new MucTraCuu { Ma = t, Ten = t })]);
        loc_trang_thai.SelectedValue = da_chon;
    }

    private void NapLyDoPhatLoc()
    {
        string da_chon = LuaChonMa(loc_ly_do);
        var lua_chon = new List<MucTraCuu> { new() { Ma = "", Ten = "Tất cả lý do" } };
        lua_chon.AddRange(cac_quy_dinh_phat.Select(q => new MucTraCuu { Ma = q.Ma, Ten = $"{q.Ma} - {q.Ten}" }));
        lua_chon.Add(new() { Ma = "nhieu", Ten = "Nhiều lỗi trong kỳ" });
        lua_chon.Add(new() { Ma = "khac", Ten = "Khác / không gắn quy định" });
        if (da_chon.Length > 0 && !lua_chon.Any(c => c.Ma == da_chon))
            lua_chon.Add(new() { Ma = da_chon, Ten = da_chon + " (đã chọn trước đó)" });
        LienKetCacLuaChon(loc_ly_do,lua_chon);
        loc_ly_do.SelectedValue = da_chon;
    }

    protected override void ApDungTimKiem() =>
        _bang.DataSource = TimKiemBangLuongBUS.TimKiem(CacBanGhi, loc_bang_luong, _tim_kiem_o_nhap.Text);

    protected override void DatNangCaoLoc()
    {
        int? SoNguyen(string chu, string nhan)
        {
            if (string.IsNullOrWhiteSpace(chu)) return null;
            if (int.TryParse(chu.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int so)) return so;
            throw new ArgumentException(nhan + " phải là số nguyên hợp lệ.");
        }
        var moi = new BoLocBangLuong
        {
            TuKhoa = loc_tu_khoa.Text, MaNhanVien = loc_ma_nv.Text, TrangThai = LuaChonMa(loc_trang_thai),
            LyDoPhat = LuaChonMa(loc_ly_do) switch { "" => CachLocLyDoPhat.TatCa, "nhieu" => CachLocLyDoPhat.NhieuLoi,
                "khac" => CachLocLyDoPhat.Khac, _ => CachLocLyDoPhat.TheoQuyDinh },
            MaQuyDinhPhat = LuaChonMa(loc_ly_do),
            Thang = SoNguyen(LuaChonMa(loc_thang),"Tháng"), Nam = SoNguyen(loc_nam.Text,"Năm"), Quy = SoNguyen(LuaChonMa(loc_quy),"Quý"),
            CoPhat = LuaChonMa(loc_co_phat) switch { "co" => true, "khong" => false, _ => null },
            PhatTu = DocGiaTriLoc(loc_phat_tu,"Tiền phạt từ"), PhatDen = DocGiaTriLoc(loc_phat_den,"Tiền phạt đến"),
            ThucNhanTu = DocGiaTriLoc(loc_luong_tu,"Lương thực nhận từ"), ThucNhanDen = DocGiaTriLoc(loc_luong_den,"Lương thực nhận đến"),
            Ghep = _nang_cao_tim_kiem.KhopBatKy ? CachGhepTimKiemLuong.BatKy : CachGhepTimKiemLuong.TatCa,
            PhuDinh = _nang_cao_tim_kiem.LoaiTruKetQuaKhop
        };
        _ = TimKiemBangLuongBUS.TimKiem(CacBanGhi,moi);
        loc_bang_luong = moi;
    }

    protected override void XoaTrangNangCaoLoc() => loc_bang_luong = new();

    private static decimal? DocGiaTriLoc(TextBox o, string nhan)
    {
        string chu = o.Text.Trim();
        if (chu.Length == 0) return null;
        // Nhận 100.000 / 100.000,25 theo tiếng Việt, và 100000.25 khi nhập số thập phân dạng máy.
        var van_hoa = chu.Contains(',') || Regex.IsMatch(chu,@"^-?\d{1,3}(\.\d{3})+$")
            ? CultureInfo.GetCultureInfo("vi-VN") : CultureInfo.InvariantCulture;
        if (decimal.TryParse(chu,NumberStyles.Number,van_hoa,out decimal so)) return so;
        o.Focus(); throw new ArgumentException(nhan + " phải là số hợp lệ.");
    }
}
