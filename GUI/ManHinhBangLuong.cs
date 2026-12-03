using BUS;
using DAO;

namespace GUI;

internal sealed partial class ManHinhBangLuong : ManHinhLuongCoSo<BangLuong>
{
    private readonly BangLuongBUS _dich_vu;
    private readonly TextBox _hang_thang_cham_cong = new()
    {
        Name="NhapCongThangBangLuong", PlaceholderText="VD: CCT001, NV001, tên nhân viên hoặc 09/2026; chọn dòng gợi ý",
        AutoCompleteMode=AutoCompleteMode.SuggestAppend, AutoCompleteSource=AutoCompleteSource.CustomSource
    };
    private List<ChamCongThang> cac_cong_thang = [];
    private readonly Dictionary<string,string> goi_y_cong_thang = new(StringComparer.OrdinalIgnoreCase);
    private readonly NumericUpDown _chuc_vu_phu_cap = SoONhap(ToiDaTien);
    private readonly NumericUpDown _tien_phat = SoONhap(ToiDaTien);
    private readonly TextBox _trang_thai = VanBanONhapCho(50);
    private readonly TextBox _nhan_vien_ten = KetQuaONhap();
    private readonly TextBox _luong_thang = new() {Name="NhapThangBangLuong",MaxLength=2,PlaceholderText="VD: 9 (từ 1 đến 12)"};
    private readonly TextBox _luong_nam = new() {Name="NhapNamBangLuong",MaxLength=4,PlaceholderText="VD: 2026"};
    private bool dang_dien_ky;
    private readonly TextBox _luong_quy = KetQuaONhap();
    private readonly TextBox _lam_viec_cac_ngay = KetQuaONhap();
    private readonly TextBox _co_ban_luong = KetQuaONhap();
    private readonly TextBox _le_tet_thuong = KetQuaONhap();
    private readonly TextBox _du_an_thuong = KetQuaONhap();
    private readonly TextBox _tham_nien_phu_cap = KetQuaONhap();
    private readonly TextBox _du_an_phu_cap = KetQuaONhap();
    private readonly TextBox _thuc_nhan_luong = KetQuaONhap();
    private readonly Button nut_xem_chi_tiet;
    private readonly TextBox ly_do_phat = VanBanONhapCho(500);
    private readonly TextBox ly_do_phu_cap_chuc_vu = VanBanONhapCho(500);
    private readonly ComboBox quy_dinh_phat = LuaChonONhap();
    private List<QuyDinhPhat> cac_quy_dinh_phat = [];

    public ManHinhBangLuong(BangLuongBUS dich_vu)
        : base("Bảng lương", dung_bo_loc_chung: false)
    {
        _dich_vu = dich_vu;
        KhoiTaoLocBangLuong();
        ThemTruong("Chấm công tháng", _hang_thang_cham_cong);
        ThemTruong("Phụ cấp chức vụ", KemViDu(_chuc_vu_phu_cap,"VD: 500.000đ; không có: 0"));
        ThemTruong("Tiền phạt", KemViDu(_tien_phat,"VD: 100.000đ; không có: 0"));
        ThemTruong("Trạng thái", _trang_thai);
        ThemTruong("Quy định phạt", quy_dinh_phat);
        ThemTruong("Lý do phạt", ly_do_phat);
        ThemTruong("Ghi chú PC chức vụ", ly_do_phu_cap_chuc_vu);
        ThemTruong("Nhân viên", _nhan_vien_ten);
        ThemTruong("Tháng", _luong_thang);
        ThemTruong("Năm", _luong_nam);
        ThemTruong("Quý", _luong_quy);
        ThemTruong("Ngày công", _lam_viec_cac_ngay);
        ThemTruong("Lương cơ bản", _co_ban_luong);
        ThemTruong("Thưởng lễ/Tết", _le_tet_thuong);
        ThemTruong("Thưởng dự án", _du_an_thuong);
        ThemTruong("Phụ cấp thâm niên", _tham_nien_phu_cap);
        ThemTruong("Phụ cấp dự án", _du_an_phu_cap);
        ThemTruong("Lương thực nhận", _thuc_nhan_luong);
        ThemNut("Tính lương", XemTruocAsync);
        _trang_thai.PlaceholderText="VD: Chờ chi trả hoặc Đã chi trả";
        ly_do_phat.PlaceholderText="VD: Đi trễ ngày 02/12; chọn quy định phạt để điền sẵn";
        ly_do_phu_cap_chuc_vu.PlaceholderText="VD: Phụ cấp trưởng phòng; bỏ trống nếu không điều chỉnh";
        foreach(var o in new[] {_nhan_vien_ten,_luong_quy,_lam_viec_cac_ngay})
            o.PlaceholderText="Tự hiện khi bấm Tính lương";
        foreach(var o in new[] {_co_ban_luong,_le_tet_thuong,_du_an_thuong,_tham_nien_phu_cap,_du_an_phu_cap,_thuc_nhan_luong})
            o.PlaceholderText="Bấm Tính lương để xem số tiền";
        _hang_thang_cham_cong.TextChanged += (_,_) =>
        {
            XoaKetQuaLuong();
            if(CongThangNhap() is ChamCongThang cong) DienKyLuong(cong.Thang,cong.Nam);
            else CapNhatQuyLuong();
        };
        _luong_thang.TextChanged += (_,_) => DoiKyLuong();
        _luong_nam.TextChanged += (_,_) => DoiKyLuong();

        ThemCot(nameof(BangLuong.Ma), "Mã");
        ThemCot(nameof(BangLuong.TenNhanVien), "Nhân viên");
        ThemCot(nameof(BangLuong.ThangLuong), "Tháng");
        ThemCot(nameof(BangLuong.NamLuong), "Năm");
        ThemCot(nameof(BangLuong.QuyLuong), "Quý");
        ThemCot(nameof(BangLuong.NgayCong), "Ngày công", "N2");
        ThemCot(nameof(BangLuong.LuongCoBan), "Lương cơ bản", "N2");
        ThemCot(nameof(BangLuong.ThuongLeTet), "Thưởng lễ/Tết", "N2");
        ThemCot(nameof(BangLuong.ThuongDuAn), "Thưởng dự án", "N2");
        ThemCot(nameof(BangLuong.PhuCapThamNien), "Phụ cấp thâm niên", "N2");
        ThemCot(nameof(BangLuong.PhuCapDuAn), "Phụ cấp dự án", "N2");
        ThemCot(nameof(BangLuong.LuongThucNhan), "Lương thực nhận", "N2");
        ThemCot(nameof(BangLuong.PhuCapChucVu), "Phụ cấp chức vụ", "N2");
        ThemCot(nameof(BangLuong.TienPhat), "Tiền phạt", "N2");
        ThemCot(nameof(BangLuong.TrangThai), "Trạng thái");
        nut_xem_chi_tiet = ThemNutChucNang("Xem chi tiết", async () => await MoChiTietBangLuongAsync());
        nut_xem_chi_tiet.Name = "XemChiTietBangLuong";
        _bang.SelectionChanged += (_, _) => CapNhatNutXemChiTiet();
        _bang.CurrentCellChanged += (_, _) => CapNhatNutXemChiTiet();
        _bang.EnabledChanged += (_, _) => CapNhatNutXemChiTiet();
        CapNhatNutXemChiTiet();
        quy_dinh_phat.Name = "ChonQuyDinhPhat";
        quy_dinh_phat.SelectionChangeCommitted += (_, _) =>
        {
            var quy_dinh = cac_quy_dinh_phat.FirstOrDefault(q => q.Ma == LuaChonMa(quy_dinh_phat));
            if (quy_dinh is null) return;
            _tien_phat.Value = quy_dinh.SoTienPhat;
            ly_do_phat.Text = quy_dinh.Ten;
        };
        _bang.CellDoubleClick += async (_, e) => await MoGiaiThichKhoanLuongAsync(e);
        _bang.CellToolTipTextNeeded += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0)
                e.ToolTipText = "Nhấp đúp để xem nguồn và cách tính của khoản này.";
        };
    }

    private async Task MoGiaiThichKhoanLuongAsync(DataGridViewCellEventArgs e)
    {
        if (!_bang.Enabled || e.RowIndex < 0 || e.ColumnIndex < 0
            || _bang.Rows[e.RowIndex].DataBoundItem is not BangLuong bl) return;
        string cot = _bang.Columns[e.ColumnIndex].DataPropertyName;
        string[] cac_khoan = [nameof(BangLuong.LuongCoBan), nameof(BangLuong.NgayCong), nameof(BangLuong.ThuongLeTet),
            nameof(BangLuong.ThuongDuAn), nameof(BangLuong.PhuCapThamNien), nameof(BangLuong.PhuCapDuAn),
            nameof(BangLuong.PhuCapChucVu), nameof(BangLuong.TienPhat), nameof(BangLuong.LuongThucNhan)];
        if (!cac_khoan.Contains(cot)) { await MoChiTietBangLuongAsync(bl); return; }
        await ThucHienAsync(async () =>
        {
            var giai_thich = await _dich_vu.LayGiaiThichAsync(bl, cot);
            if (IsDisposed) return;
            using var hop_thoai = new HopThoaiGiaiThichKhoanLuong(bl, giai_thich);
            hop_thoai.ShowDialog(TopLevelControl ?? this);
        });
    }

    private void CapNhatNutXemChiTiet()
    {
        nut_xem_chi_tiet.Enabled = _bang.Enabled && _bang.SelectedRows.Count == 1
            && _bang.CurrentRow?.DataBoundItem is BangLuong;
    }

    // Mở bản ghi đang chọn, kể cả sau khi tìm kiếm hoặc sắp xếp bảng.
    private async Task MoChiTietBangLuongAsync(BangLuong? ban_ghi = null)
    {
        if (ban_ghi is null && _bang.SelectedRows.Count != 1) return;
        if ((ban_ghi ?? _bang.CurrentRow?.DataBoundItem) is not BangLuong bl) return;
        await ThucHienAsync(async () =>
        {
            var cac_khoan = await _dich_vu.LayTatCaGiaiThichAsync(bl);
            if (IsDisposed) return;
            using var chi_tiet = new HopThoaiChiTietBangLuong(bl, cac_khoan);
            chi_tiet.ShowDialog(TopLevelControl ?? this);
        });
    }

    protected override Task<string> XemMaTiepTheoAsync() => _dich_vu.XemMaTiepTheoAsync();

    protected override async Task TaiCacBanGhiAsync()
    {
        cac_quy_dinh_phat = await _dich_vu.LayQuyDinhPhatAsync();
        NapLyDoPhatLoc();
        LienKetCacLuaChon(quy_dinh_phat, new List<MucTraCuu> { new() { Ma = "", Ten = "Không chọn / nhập tiền phạt thủ công" } }
            .Concat(cac_quy_dinh_phat.Select(q => new MucTraCuu { Ma = q.Ma, Ten = $"{q.Ma} - {q.Ten} ({q.SoTienPhat:N0} đ)" })).ToList());
        cac_cong_thang = await _dich_vu.LayChamCongThangAsync();
        NapGoiYCongThang();
        var cac_bang_luong = await _dich_vu.LayDanhSachAsync();
        DatCacBanGhi(cac_bang_luong);
        NapTrangThaiLoc(cac_bang_luong);
    }

    protected override void DienCacDuLieuNhap()
    {
        if (_bang.CurrentRow?.DataBoundItem is not BangLuong muc)
            return;

        _da_chon_ma = muc.Ma;
        var cong=cac_cong_thang.FirstOrDefault(c=>c.Ma==muc.MaChamCongThang);
        _hang_thang_cham_cong.Text = cong is null ? muc.MaChamCongThang : TenGoiYCong(cong);
        _chuc_vu_phu_cap.Value = muc.PhuCapChucVu;
        _tien_phat.Value = muc.TienPhat;
        quy_dinh_phat.SelectedValue = muc.MaQuyDinhPhat ?? "";
        _trang_thai.Text = muc.TrangThai;
        ly_do_phat.Text = muc.LyDoPhat;
        ly_do_phu_cap_chuc_vu.Text = muc.LyDoPhuCapChucVu;
        HienThiKetQua(muc);
    }

    protected override void XoaTrangCacDuLieuNhap()
    {
        _hang_thang_cham_cong.Clear();
        _chuc_vu_phu_cap.Value = 0;
        _tien_phat.Value = 0;
        quy_dinh_phat.SelectedValue = "";
        _trang_thai.Text = "Chờ chi trả";
        ly_do_phat.Clear();
        ly_do_phu_cap_chuc_vu.Clear();
        _luong_thang.Clear();
        _luong_nam.Clear();
        XoaKetQuaLuong();
    }

    private void XoaKetQuaLuong()
    {
        _nhan_vien_ten.Clear();
        _luong_quy.Clear();
        _lam_viec_cac_ngay.Clear();
        _co_ban_luong.Clear();
        _le_tet_thuong.Clear();
        _du_an_thuong.Clear();
        _tham_nien_phu_cap.Clear();
        _du_an_phu_cap.Clear();
        _thuc_nhan_luong.Clear();
    }

    private async Task XemTruocAsync()
    {
        var ket_qua = await _dich_vu.TinhLuongAsync(
            MaCongTheoKyNhap(), _chuc_vu_phu_cap.Value, _tien_phat.Value, _trang_thai.Text,
            ly_do_phat.Text, ly_do_phu_cap_chuc_vu.Text, LuaChonMa(quy_dinh_phat));
        HienThiKetQua(ket_qua);
    }

    private void HienThiKetQua(BangLuong muc)
    {
        _nhan_vien_ten.Text = muc.TenNhanVien;
        DienKyLuong(muc.ThangLuong,muc.NamLuong);
        _luong_quy.Text = muc.QuyLuong.ToString();
        _lam_viec_cac_ngay.Text = muc.NgayCong.ToString("N2");
        _co_ban_luong.Text = muc.LuongCoBan.ToString("N2");
        _le_tet_thuong.Text = muc.ThuongLeTet.ToString("N2");
        _du_an_thuong.Text = muc.ThuongDuAn.ToString("N2");
        _tham_nien_phu_cap.Text = muc.PhuCapThamNien.ToString("N2");
        _du_an_phu_cap.Text = muc.PhuCapDuAn.ToString("N2");
        _thuc_nhan_luong.Text = muc.LuongThucNhan.ToString("N2");
    }

    protected override Task<string> LuuBanGhiAsync()
    {
        string ma_cong=MaCongTheoKyNhap();
        if (_tien_phat.Value > 0 && string.IsNullOrWhiteSpace(ly_do_phat.Text))
            throw new ArgumentException("Hãy nhập lý do phạt trước khi lưu bảng lương có tiền phạt.");
        return string.IsNullOrEmpty(_da_chon_ma)
            ? _dich_vu.ThemAsync(ma_cong, _chuc_vu_phu_cap.Value, _tien_phat.Value, _trang_thai.Text,
                ly_do_phat.Text, ly_do_phu_cap_chuc_vu.Text, LuaChonMa(quy_dinh_phat))
            : _dich_vu.SuaAsync(_da_chon_ma, ma_cong, _chuc_vu_phu_cap.Value, _tien_phat.Value, _trang_thai.Text,
                ly_do_phat.Text, ly_do_phu_cap_chuc_vu.Text, LuaChonMa(quy_dinh_phat));
    }

    protected override Task XoaBanGhiAsync() => _dich_vu.XoaAsync(_da_chon_ma);

    private static string TenGoiYCong(ChamCongThang c) => $"{c.Ma} - {c.TenNhanVien} · {c.Thang:00}/{c.Nam}";

    private void NapGoiYCongThang()
    {
        goi_y_cong_thang.Clear();
        foreach(var c in cac_cong_thang)
        {
            string ten=c.TenNhanVien.StartsWith(c.MaNhanVien+" - ",StringComparison.OrdinalIgnoreCase)
                ? c.TenNhanVien[(c.MaNhanVien.Length+3)..] : c.TenNhanVien;
            // Mỗi dòng đều có mã CCT để phân biệt một người có nhiều kỳ công.
            foreach(string goi_y in new[] {TenGoiYCong(c),$"{c.TenNhanVien} · {c.Thang:00}/{c.Nam} · {c.Ma}",
                $"{ten} · {c.Thang:00}/{c.Nam} · {c.Ma}",$"{c.Thang:00}/{c.Nam} · {c.TenNhanVien} · {c.Ma}"})
                goi_y_cong_thang[goi_y]=c.Ma;
        }
        var nguon=new AutoCompleteStringCollection();
        nguon.AddRange(goi_y_cong_thang.Keys.ToArray());
        _hang_thang_cham_cong.AutoCompleteCustomSource=nguon;
    }

    private ChamCongThang? CongThangNhap()
    {
        string chu=_hang_thang_cham_cong.Text.Trim();
        var cong=cac_cong_thang.FirstOrDefault(c=>string.Equals(c.Ma,chu,StringComparison.OrdinalIgnoreCase));
        if(cong is not null) return cong;
        return goi_y_cong_thang.TryGetValue(chu,out string? ma) ? cac_cong_thang.FirstOrDefault(c=>c.Ma==ma) : null;
    }

    private void DienKyLuong(int thang,int nam)
    {
        dang_dien_ky=true;
        try { _luong_thang.Text=thang.ToString(); _luong_nam.Text=nam.ToString(); }
        finally { dang_dien_ky=false; }
        CapNhatQuyLuong();
    }

    private void DoiKyLuong()
    {
        if(dang_dien_ky) return;
        XoaKetQuaLuong();
        CapNhatQuyLuong();
    }

    private void CapNhatQuyLuong() => _luong_quy.Text =
        int.TryParse(_luong_thang.Text.Trim(),out int thang) && thang is >=1 and <=12 ? ((thang-1)/3+1).ToString() : "";

    private string MaCongTheoKyNhap()
    {
        if(!int.TryParse(_luong_thang.Text.Trim(),System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out int thang)
            || thang is <1 or >12) throw new ArgumentException("Tháng lương phải là số từ 1 đến 12. Ví dụ: 9.");
        if(!int.TryParse(_luong_nam.Text.Trim(),System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out int nam)
            || nam is <1753 or >9999) throw new ArgumentException("Năm lương phải từ 1753 đến 9999. Ví dụ: 2026.");
        if(string.IsNullOrEmpty(_da_chon_ma)) KiemTraKyThemMoi.Ky(thang,nam,"Kỳ bảng lương");
        var da_chon=CongThangNhap() ?? throw new ArgumentException("Hãy nhập đúng mã CCT hoặc chọn một dòng gợi ý có nhân viên và tháng/năm.");
        // Khi đổi kỳ, lấy đúng công của cùng nhân viên; không dùng công tháng cũ để tính tháng mới.
        var dung_ky=cac_cong_thang.FirstOrDefault(c=>c.MaNhanVien==da_chon.MaNhanVien && c.Thang==thang && c.Nam==nam)
            ?? throw new ArgumentException($"Nhân viên {da_chon.MaNhanVien} chưa có chấm công tháng {thang:00}/{nam}. Hãy lập chấm công tháng trước.");
        if(dung_ky.Ma!=da_chon.Ma) _hang_thang_cham_cong.Text=TenGoiYCong(dung_ky);
        return dung_ky.Ma;
    }

    private static Control KemViDu(Control o, string vi_du)
    {
        var dong=new TableLayoutPanel {ColumnCount=2,RowCount=1,Margin=Padding.Empty};
        dong.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        dong.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,175));
        o.Dock=DockStyle.Fill; o.Margin=Padding.Empty;
        dong.Controls.Add(o,0,0);
        dong.Controls.Add(new Label {Text=vi_du,Dock=DockStyle.Fill,ForeColor=Color.DimGray,
            TextAlign=ContentAlignment.MiddleLeft,Margin=new Padding(6,0,0,0),AutoEllipsis=true},1,0);
        return dong;
    }
}
