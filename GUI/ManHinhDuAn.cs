using System.Collections;
using System.Globalization;
using BUS;
using DAO;

namespace GUI;

// GUI đổi chế độ và trình bày dữ liệu; kiểm tra nghiệp vụ ở BUS, SQL nằm trong DAO.
public sealed class ManHinhDuAn : Form
{
    private readonly DuAnBUS _dich_vu;
    private readonly TraCuuDuAnBUS _cac_muc_tra_cuu;
    private readonly PhongBanBUS? _phong_ban_dich_vu;
    private readonly NhanVienBUS? _nhan_vien_dich_vu;
    private readonly DateTimePicker _bat_dau_ngay = NgayONhap(false), _han_hoan_thanh = NgayONhap(false), _ket_thuc_ngay = NgayONhap(true);
    private readonly ComboBox _phong_ban = LuaChonONhap(), _quan_ly = LuaChonONhap();
    private readonly TextBox _trang_thai = new() { MaxLength = 50 };
    private readonly ComboBox _tim_kiem_phong_ban = LuaChonONhap(), _tim_kiem_quan_ly = LuaChonONhap();
    private readonly ComboBox _tim_kiem_trang_thai = HoTroLocGiaoDien.TaoDanhSach();
    private readonly DateTimePicker _tim_kiem_bat_dau_tu = NgayONhap(true), _tim_kiem_bat_dau_den = NgayONhap(true);
    private ArrayList _da_luu_tam_cac_muc = new();
    private BoLocDuAn? _da_ap_dung_loc;
    private DuAnThaoTac _hien_tai_thao_tac = DuAnThaoTac.Them;
    private string _da_chon_ma = string.Empty;
    private string _tiep_theo_du_an_ma = string.Empty;
    private bool _dang_cap_nhat_danh_sach;
    private bool _dang_xu_ly;

    private readonly Button _nut_them = TaoNut("Thêm");
    private readonly Button _nut_sua = TaoNut("Sửa");
    private readonly Button _nut_xoa = TaoNut("Xóa");
    private readonly Button _nut_tim_kiem = TaoNut("Tìm kiếm nâng cao");
    private readonly Button _nut_luu = TaoNut("Lưu dự án mới");
    private readonly Button _nut_moi = TaoNut("Làm mới");
    private readonly Button _nut_tai = TaoNut("Tải lại");
    private readonly Label _che_do_nhan = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.FromArgb(24, 90, 140), AutoEllipsis = true };
    private readonly Label _ban_ghi_nhan = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.DimGray };
    private readonly TextBox _o_chu_ma = new() { ReadOnly = true, TabStop = false, MaxLength = 25 };
    private readonly TextBox _o_chu_ten = new() { MaxLength = 200 };
    private readonly NumericUpDown _ngan_sach = new() { DecimalPlaces = 2, ThousandsSeparator = true, Minimum = 0, Maximum = 9999999999999999.99m, Increment = 100000 };
    private readonly TextBox _o_chu_mo_ta = new() { MaxLength = 2000, Multiline = true, ScrollBars = ScrollBars.Vertical };
    private readonly TextBox _nhanh_tim_kiem = new() { Dock = DockStyle.Fill, PlaceholderText = "Tìm mã, tên, trạng thái, phòng ban hoặc người quản lý..." };
    private readonly TextBox _tim_kiem_ma = new() { MaxLength = 25, PlaceholderText = "Ví dụ: DA001" };
    private readonly TextBox _tim_kiem_ten = new() { MaxLength = 100, PlaceholderText = "Ví dụ: Hệ thống nhân sự" };
    private readonly TextBox _tim_kiem_mo_ta = new() { MaxLength = 2000, PlaceholderText = "Nhập nội dung cần tìm" };
    private readonly TextBox _tim_kiem_ngan_sach_tu = new() { PlaceholderText = "Không giới hạn" };
    private readonly TextBox _tim_kiem_ngan_sach_den = new() { PlaceholderText = "Không giới hạn" };
    private readonly ComboBox _tim_kiem_khop = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 245 };
    private readonly CheckBox _tim_kiem_loai_tru = new() { Text = "Loại trừ kết quả khớp", AutoSize = true, Margin = new Padding(8, 7, 12, 0) };
    private readonly Button _nut_ap_dung_tim_kiem = TaoNut("Tìm kiếm");
    private readonly Button _nut_xoa_trang_tim_kiem = TaoNut("Xóa bộ lọc");
    private readonly Label _tim_kiem_tong_hop = new() { Dock = DockStyle.Fill, ForeColor = Color.DimGray, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Text = "Chưa áp dụng bộ lọc." };
    private readonly Panel _noi_dung_khung = new() { Dock = DockStyle.Fill };
    private readonly TableLayoutPanel _nhap_lieu_khung = new() { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 5 };
    private readonly TableLayoutPanel _tim_kiem_khung = new() { Dock = DockStyle.Fill, Padding = new Padding(4), ColumnCount = 1, RowCount = 4 };
    private readonly TableLayoutPanel _nhanh_khung = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
    private readonly TableLayoutPanel _bo_cuc = new() { Dock = DockStyle.Fill, Padding = new Padding(8), ColumnCount = 1, RowCount = 7 };
    private readonly ListView _du_an_danh_sach = new()
    {
        Dock = DockStyle.Fill,
        View = View.Details,
        FullRowSelect = true,
        MultiSelect = false,
        HideSelection = false,
        GridLines = true
    };

    public ManHinhDuAn(DuAnBUS dich_vu, TraCuuDuAnBUS cac_muc_tra_cuu,
        PhongBanBUS? phong_ban_dich_vu = null, NhanVienBUS? nhan_vien_dich_vu = null)
    {
        _dich_vu = dich_vu;
        _cac_muc_tra_cuu = cac_muc_tra_cuu;
        _phong_ban_dich_vu = phong_ban_dich_vu;
        _nhan_vien_dich_vu = nhan_vien_dich_vu;
        Text = "Quản lý dự án";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1100, 720);
        MinimumSize = new Size(720, 460);
        Font = new Font("Segoe UI", 9.5f);
        _tim_kiem_khop.Items.AddRange(["Khớp tất cả thông tin", "Khớp ít nhất một thông tin"]);
        _tim_kiem_khop.SelectedIndex = 0;
        _tim_kiem_bat_dau_tu.Checked = _tim_kiem_bat_dau_den.Checked = false;
        foreach (var cot in new[] { ("Mã dự án", 90), ("Tên dự án", 180), ("Phòng ban", 140),
            ("Người quản lý", 150), ("Trạng thái", 130), ("Ngân sách (đ)", 140),
            ("Ngày bắt đầu", 110), ("Hạn hoàn thành", 120), ("Ngày kết thúc", 110), ("Mô tả", 220) })
            _du_an_danh_sach.Columns.Add(cot.Item1, cot.Item2);
        _du_an_danh_sach.Columns[5].TextAlign = HorizontalAlignment.Right;
        TaoBoCuc();
        GanSuKienCacSuKien();
        ChuyenCheDo(DuAnThaoTac.Them);
        Shown += async (_, _) => await ThucHienAsync(TaiLaiCotLoiAsync);
        BoCucCotBang.ApDung(this);
    }

    private void TaoBoCuc()
    {
        foreach (int chieu_cao in new[] { 42, 28, 220, 40, 34 })
            _bo_cuc.RowStyles.Add(new RowStyle(SizeType.Absolute, chieu_cao));
        _bo_cuc.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _bo_cuc.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        var thanh_cong_cu = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        thanh_cong_cu.Controls.AddRange([_nut_them, _nut_sua, _nut_xoa, _nut_tim_kiem]);
        _bo_cuc.Controls.Add(thanh_cong_cu, 0, 0);
        _bo_cuc.Controls.Add(_che_do_nhan, 0, 1);
        CauHinhCacTruong(_nhap_lieu_khung, 5, 40);
        ThemTruong(_nhap_lieu_khung, "Mã dự án:", _o_chu_ma, 0, 0);
        ThemTruong(_nhap_lieu_khung, "Tên dự án:", _o_chu_ten, 2, 0);
        ThemTruong(_nhap_lieu_khung, "Ngân sách (đ):", _ngan_sach, 0, 1);
        ThemTruong(_nhap_lieu_khung, "Trạng thái:", _trang_thai, 2, 1);
        ThemTruong(_nhap_lieu_khung, "Ngày bắt đầu:", _bat_dau_ngay, 0, 2);
        ThemTruong(_nhap_lieu_khung, "Hạn hoàn thành:", _han_hoan_thanh, 2, 2);
        ThemTruong(_nhap_lieu_khung, "Ngày kết thúc:", _ket_thuc_ngay, 0, 3);
        ThemTruong(_nhap_lieu_khung, "Phòng ban:", VoiTraCuu(_phong_ban, _phong_ban_dich_vu is not null,
            () => ThucHienAsync(TraCuuPhongBanAsync)), 2, 3);
        ThemTruong(_nhap_lieu_khung, "Người quản lý:", VoiTraCuu(_quan_ly, _nhan_vien_dich_vu is not null,
            () => ThucHienAsync(TraCuuQuanLyAsync)), 0, 4);
        ThemTruong(_nhap_lieu_khung, "Mô tả:", _o_chu_mo_ta, 2, 4);
        TaoTimKiemKhung();
        _noi_dung_khung.Controls.Add(_nhap_lieu_khung);
        _noi_dung_khung.Controls.Add(_tim_kiem_khung);
        _bo_cuc.Controls.Add(_noi_dung_khung, 0, 2);
        var cac_thao_tac = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        cac_thao_tac.Controls.AddRange([_nut_luu, _nut_moi, _nut_tai]);
        _bo_cuc.Controls.Add(cac_thao_tac, 0, 3);
        _nhanh_khung.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        _nhanh_khung.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ThemTruong(_nhanh_khung, "Tìm nhanh:", _nhanh_tim_kiem, 0, 0);
        _bo_cuc.Controls.Add(_nhanh_khung, 0, 4);
        _bo_cuc.Controls.Add(_du_an_danh_sach, 0, 5);
        _bo_cuc.Controls.Add(_ban_ghi_nhan, 0, 6);
        Controls.Add(_bo_cuc);
    }

    private static void CauHinhCacTruong(TableLayoutPanel khung, int cac_dong, int chieu_cao)
    {
        khung.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        khung.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        khung.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        khung.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        for (int dong = 0; dong < cac_dong; dong++) khung.RowStyles.Add(new RowStyle(SizeType.Absolute, chieu_cao));
    }

    private void TaoTimKiemKhung()
    {
        var khung=new KhungTimKiemNangCao(khop:_tim_kiem_khop,loai_tru:_tim_kiem_loai_tru,nut_tim:_nut_ap_dung_tim_kiem,nut_xoa:_nut_xoa_trang_tim_kiem);
        _tim_kiem_ngan_sach_tu.PlaceholderText="Từ; VD: 10.000.000";_tim_kiem_ngan_sach_den.PlaceholderText="Đến; VD: 100.000.000";
        khung.ThemTruong("Mã dự án:",_tim_kiem_ma);khung.ThemTruong("Tên dự án:",_tim_kiem_ten);
        khung.ThemTruong("Phòng ban:",_tim_kiem_phong_ban);khung.ThemTruong("Người quản lý:",_tim_kiem_quan_ly);
        khung.ThemTruong("Trạng thái:",_tim_kiem_trang_thai);khung.ThemTruong("Mô tả:",_tim_kiem_mo_ta);
        khung.ThemTruong("Ngân sách từ/đến:",KhungTimKiemNangCao.TaoKhoang(_tim_kiem_ngan_sach_tu,_tim_kiem_ngan_sach_den));
        khung.ThemTruong("Bắt đầu từ/đến:",KhungTimKiemNangCao.TaoKhoang(_tim_kiem_bat_dau_tu,_tim_kiem_bat_dau_den));
        HoTroLocGiaoDien.DatVaoKhung(_tim_kiem_khung,khung,_tim_kiem_tong_hop);
    }

    private static Button TaoNut(string van_ban) => new() { Text = van_ban, AutoSize = true, MinimumSize = new Size(80, 30), Margin = new Padding(3) };

    private static void ThemTruong(TableLayoutPanel khung, string nhan, Control du_lieu_nhap, int cot, int dong)
    {
        khung.Controls.Add(new Label { Text = nhan, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, cot, dong);
        du_lieu_nhap.Dock = DockStyle.Fill;
        du_lieu_nhap.Margin = new Padding(3, 4, 8, 3);
        khung.Controls.Add(du_lieu_nhap, cot + 1, dong);
    }

    private void GanSuKienCacSuKien()
    {
        _nut_them.Click += async (_, _) =>
        {
            if (_dang_xu_ly) return;
            ChuyenCheDo(DuAnThaoTac.Them);
            await ThucHienAsync(LamMoiTiepTheoMaCotLoiAsync);
        };
        _nut_sua.Click += (_, _) => ChuyenCheDo(DuAnThaoTac.Sua);
        _nut_xoa.Click += (_, _) => ChuyenCheDo(DuAnThaoTac.Xoa);
        _nut_tim_kiem.Click += (_, _) => ChuyenCheDo(DuAnThaoTac.TimKiem);
        _nut_luu.Click += async (_, _) => await LuuAsync();
        _nut_tai.Click += async (_, _) => await ThucHienAsync(TaiLaiCotLoiAsync);
        _nut_moi.Click += async (_, _) =>
        {
            if (_dang_xu_ly) return;
            DatLaiNhapLieu();
            if (_hien_tai_thao_tac == DuAnThaoTac.Them) await ThucHienAsync(LamMoiTiepTheoMaCotLoiAsync);
        };
        _nut_ap_dung_tim_kiem.Click += (_, _) => ApDungTimKiem();
        _nut_xoa_trang_tim_kiem.Click += (_, _) => XoaTrangTimKiem();
        _nhanh_tim_kiem.TextChanged += (_, _) => KetXuatDanhSach(LocDaLuuTamCacMuc());
        _du_an_danh_sach.SelectedIndexChanged += (_, _) =>
        {
            if (!_dang_cap_nhat_danh_sach && !_dang_xu_ly) ChonTuDanhSach();
        };
        foreach (TextBox du_lieu_nhap in new[] { _tim_kiem_ma, _tim_kiem_ten, _tim_kiem_mo_ta, _tim_kiem_ngan_sach_tu, _tim_kiem_ngan_sach_den })
            du_lieu_nhap.KeyDown += (_, tham_so) =>
            {
                if (tham_so.KeyCode != Keys.Enter || tham_so.SuppressKeyPress) return;
                tham_so.SuppressKeyPress = true;
                ApDungTimKiem();
            };
    }

    private void ChuyenCheDo(DuAnThaoTac thao_tac)
    {
        if (_dang_xu_ly) return;
        _hien_tai_thao_tac = thao_tac;
        DatLaiNhapLieu(xoa_trang_lua_chon: thao_tac is DuAnThaoTac.Them or DuAnThaoTac.TimKiem);
        if (thao_tac is DuAnThaoTac.Sua or DuAnThaoTac.Xoa) ChonTuDanhSach();
        SuaCheDoHienThi();
    }

    private void SuaCheDoHienThi()
    {
        bool co_lua_chon = _da_chon_ma.Length > 0;
        bool che_do_tim = _hien_tai_thao_tac == DuAnThaoTac.TimKiem;
        bool xoa_che_do = _hien_tai_thao_tac == DuAnThaoTac.Xoa;
        _nhap_lieu_khung.Visible = !che_do_tim;
        _tim_kiem_khung.Visible = che_do_tim;
        if (che_do_tim) _tim_kiem_khung.BringToFront(); else _nhap_lieu_khung.BringToFront();
        _nhap_lieu_khung.Enabled = !_dang_xu_ly && (_hien_tai_thao_tac == DuAnThaoTac.Them || co_lua_chon);
        _tim_kiem_khung.Enabled = _nhanh_khung.Enabled = !_dang_xu_ly;
        _o_chu_ten.ReadOnly = _o_chu_mo_ta.ReadOnly = xoa_che_do;
        _ngan_sach.ReadOnly = xoa_che_do;
        _ngan_sach.Enabled = !xoa_che_do;
        _trang_thai.ReadOnly = xoa_che_do;
        _bat_dau_ngay.Enabled = _han_hoan_thanh.Enabled = _ket_thuc_ngay.Enabled = !xoa_che_do;
        _phong_ban.Parent!.Enabled = _quan_ly.Parent!.Enabled = !xoa_che_do;
        _bo_cuc.RowStyles[2].Height = che_do_tim ? 284 : 220;
        _bo_cuc.RowStyles[4].Height = che_do_tim ? 0 : 34;
        _nhanh_khung.Visible = !che_do_tim;
        _nut_moi.Visible = _nut_luu.Visible = !che_do_tim;
        _nut_moi.Enabled = _nut_tai.Enabled = _du_an_danh_sach.Enabled = !_dang_xu_ly;
        _nut_luu.Enabled = !_dang_xu_ly && (_hien_tai_thao_tac == DuAnThaoTac.Them || co_lua_chon);
        _nut_luu.Text = _hien_tai_thao_tac switch { DuAnThaoTac.Sua => "Lưu thay đổi", DuAnThaoTac.Xoa => "Xác nhận xóa", _ => "Lưu dự án mới" };
        _che_do_nhan.Text = _hien_tai_thao_tac switch
        {
            DuAnThaoTac.Sua => co_lua_chon ? $"Sửa dự án [{_da_chon_ma}]" : "Sửa: chọn dự án trong bảng bên dưới",
            DuAnThaoTac.Xoa => co_lua_chon ? $"Xóa dự án [{_da_chon_ma}]" : "Xóa: chọn dự án trong bảng bên dưới",
            DuAnThaoTac.TimKiem => "Tìm kiếm dự án",
            _ => "Thêm dự án mới"
        };
        Button dang_hoat_dong_nut = _hien_tai_thao_tac switch { DuAnThaoTac.Sua => _nut_sua, DuAnThaoTac.Xoa => _nut_xoa, DuAnThaoTac.TimKiem => _nut_tim_kiem, _ => _nut_them };
        foreach (Button nut in new[] { _nut_them, _nut_sua, _nut_xoa, _nut_tim_kiem })
        {
            Color mau = ReferenceEquals(nut, dang_hoat_dong_nut) ? Color.FromArgb(22, 128, 96) : Color.FromArgb(44, 85, 119);
            nut.UseVisualStyleBackColor = false;
            nut.FlatStyle = FlatStyle.Flat;
            nut.FlatAppearance.BorderSize = 0;
            nut.BackColor = mau;
            nut.ForeColor = Color.White;
            nut.FlatAppearance.MouseOverBackColor = ControlPaint.Light(mau, .12f);
            nut.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(mau, .12f);
        }
    }

    private void DatLaiNhapLieu(bool xoa_trang_lua_chon = true)
    {
        _dang_cap_nhat_danh_sach = true;
        try
        {
            _da_chon_ma = string.Empty;
            _o_chu_ma.Text = _hien_tai_thao_tac == DuAnThaoTac.Them ? _tiep_theo_du_an_ma : string.Empty;
            _o_chu_ten.Clear();
            _ngan_sach.Value = 0;
            _trang_thai.Text = "Chưa bắt đầu";
            _bat_dau_ngay.Value = _han_hoan_thanh.Value = _ket_thuc_ngay.Value = DateTime.Today;
            _ket_thuc_ngay.Checked = false;
            _phong_ban.SelectedIndex = _quan_ly.SelectedIndex = -1;
            _o_chu_mo_ta.Clear();
            if (xoa_trang_lua_chon) _du_an_danh_sach.SelectedItems.Clear();
        }
        finally { _dang_cap_nhat_danh_sach = false; }
        SuaCheDoHienThi();
    }

    private void ChonTuDanhSach()
    {
        if (_hien_tai_thao_tac is not (DuAnThaoTac.Sua or DuAnThaoTac.Xoa)) return;
        if (_du_an_danh_sach.SelectedItems.Count != 1 || _du_an_danh_sach.SelectedItems[0].Tag is not DuAn muc)
        {
            DatLaiNhapLieu(xoa_trang_lua_chon: false);
            return;
        }
        _da_chon_ma = muc.Ma;
        _o_chu_ma.Text = muc.Ma;
        _o_chu_ten.Text = muc.Ten;
        _ngan_sach.Value = muc.NganSach;
        _trang_thai.Text = muc.TrangThai;
        _bat_dau_ngay.Value = muc.NgayBatDau;
        _han_hoan_thanh.Value = muc.HanHoanThanh;
        _ket_thuc_ngay.Value = muc.NgayKetThuc ?? DateTime.Today;
        _ket_thuc_ngay.Checked = muc.NgayKetThuc.HasValue;
        _phong_ban.SelectedValue = muc.MaPhongBan;
        _quan_ly.SelectedValue = muc.QuanLyMa;
        _o_chu_mo_ta.Text = muc.MoTa;
        SuaCheDoHienThi();
    }

    private async Task TaiLaiCotLoiAsync()
    {
        string phong_ban_ma = LuaChonMa(_tim_kiem_phong_ban), quan_ly_ma = LuaChonMa(_tim_kiem_quan_ly);
        var danh_sach_phong_ban = await _cac_muc_tra_cuu.LayPhongBanAsync();
        var danh_sach_quan_ly = await _cac_muc_tra_cuu.LayNhanVienAsync();
        if (IsDisposed) return;
        LienKetCacLuaChon(_phong_ban, danh_sach_phong_ban);
        LienKetCacLuaChon(_quan_ly, danh_sach_quan_ly);
        LienKetCacLuaChon(_tim_kiem_phong_ban, [new MucTraCuu { Ma = "", Ten = "Tất cả" }, .. danh_sach_phong_ban]);
        LienKetCacLuaChon(_tim_kiem_quan_ly, [new MucTraCuu { Ma = "", Ten = "Tất cả" }, .. danh_sach_quan_ly]);
        _tim_kiem_phong_ban.SelectedValue = phong_ban_ma;
        _tim_kiem_quan_ly.SelectedValue = quan_ly_ma;
        var cac_muc = await _dich_vu.LayDanhSachAsync();
        if (IsDisposed) return;
        _da_luu_tam_cac_muc = new ArrayList(cac_muc);
        HoTroLocGiaoDien.Nap(_tim_kiem_trang_thai,cac_muc.Select(m=>m.TrangThai));
        KetXuatDanhSach(LocDaLuuTamCacMuc());
        if (_hien_tai_thao_tac == DuAnThaoTac.Them) await LamMoiTiepTheoMaCotLoiAsync();
    }

    private async Task LamMoiTiepTheoMaCotLoiAsync()
    {
        string ma_tiep_theo = await _dich_vu.XemMaTiepTheoAsync();
        if (IsDisposed) return;
        _tiep_theo_du_an_ma = ma_tiep_theo;
        if (_hien_tai_thao_tac == DuAnThaoTac.Them) _o_chu_ma.Text = ma_tiep_theo;
    }

    private async Task LuuAsync()
    {
        if (_dang_xu_ly || _hien_tai_thao_tac == DuAnThaoTac.TimKiem) return;
        if (_hien_tai_thao_tac != DuAnThaoTac.Them && _da_chon_ma.Length == 0)
        {
            MessageBox.Show(this, "Chọn một dự án trong bảng bên dưới.", "Chọn dự án", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (_hien_tai_thao_tac == DuAnThaoTac.Xoa && MessageBox.Show(this, $"Xóa dự án {_da_chon_ma} - {_o_chu_ten.Text}?", "Xác nhận xóa", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        await ThucHienAsync(async () =>
        {
            bool xoa_che_do = _hien_tai_thao_tac == DuAnThaoTac.Xoa;
            string da_luu_ma = _da_chon_ma;
            if (xoa_che_do) await _dich_vu.XoaAsync(_da_chon_ma);
            else da_luu_ma = await _dich_vu.LuuAsync(new DuAn
            {
                Ma = _hien_tai_thao_tac == DuAnThaoTac.Them ? string.Empty : _da_chon_ma,
                Ten = _o_chu_ten.Text,
                MoTa = _o_chu_mo_ta.Text,
                NganSach = _ngan_sach.Value,
                NgayBatDau = _bat_dau_ngay.Value.Date,
                HanHoanThanh = _han_hoan_thanh.Value.Date,
                NgayKetThuc = _ket_thuc_ngay.Checked ? _ket_thuc_ngay.Value.Date : null,
                MaPhongBan = LuaChonMa(_phong_ban),
                QuanLyMa = LuaChonMa(_quan_ly),
                TrangThai = _trang_thai.Text
            });
            await TaiLaiCotLoiAsync();
            if (!IsDisposed) MessageBox.Show(this, xoa_che_do ? $"Đã xóa dự án {da_luu_ma}." : $"Đã lưu dự án {da_luu_ma}.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
        });
    }

    private async Task ThucHienAsync(Func<Task> thao_tac)
    {
        if (_dang_xu_ly || IsDisposed) return;
        _dang_xu_ly = true;
        UseWaitCursor = true;
        SuaCheDoHienThi();
        try { await thao_tac(); }
        catch (Exception ex)
        {
            if (!IsDisposed) MessageBox.Show(this, ex.Message, "Dự án", MessageBoxButtons.OK, ex is ArgumentException or InvalidOperationException ? MessageBoxIcon.Warning : MessageBoxIcon.Error);
        }
        finally
        {
            _dang_xu_ly = false;
            if (!IsDisposed) { UseWaitCursor = false; SuaCheDoHienThi(); }
        }
    }

    private ArrayList LocDaLuuTamCacMuc()
    {
        ArrayList nguon = _da_ap_dung_loc is null ? _da_luu_tam_cac_muc : new ArrayList(_dich_vu.TimKiemTheoBoLoc(_da_luu_tam_cac_muc, _da_ap_dung_loc));
        return new ArrayList(_dich_vu.TimKiem(nguon, _nhanh_tim_kiem.Text));
    }

    private void ApDungTimKiem()
    {
        try
        {
            var loc = new BoLocDuAn
            {
                Ma = _tim_kiem_ma.Text,
                Ten = _tim_kiem_ten.Text,
                MoTa = _tim_kiem_mo_ta.Text,
                NganSachTu = DocNganSach(_tim_kiem_ngan_sach_tu, "Ngân sách từ"),
                NganSachDen = DocNganSach(_tim_kiem_ngan_sach_den, "Ngân sách đến"),
                MaPhongBan = LuaChonMa(_tim_kiem_phong_ban),
                QuanLyMa = LuaChonMa(_tim_kiem_quan_ly),
                TrangThai = HoTroLocGiaoDien.GiaTri(_tim_kiem_trang_thai),
                LuaChonChinhXac=true,
                BatDauTu = _tim_kiem_bat_dau_tu.Checked ? _tim_kiem_bat_dau_tu.Value.Date : null,
                BatDauDen = _tim_kiem_bat_dau_den.Checked ? _tim_kiem_bat_dau_den.Value.Date : null,
                KhopBatKy = _tim_kiem_khop.SelectedIndex == 1,
                LoaiTruKetQuaKhop = _tim_kiem_loai_tru.Checked
            };
            var ket_qua = _dich_vu.TimKiemTheoBoLoc(_da_luu_tam_cac_muc, loc);
            _da_ap_dung_loc = loc;
            _nhanh_tim_kiem.Clear();
            KetXuatDanhSach(new ArrayList(ket_qua));
            _tim_kiem_tong_hop.Text = $"Tìm thấy {ket_qua.Count} dự án.";
        }
        catch (ArgumentException ex) { MessageBox.Show(this, ex.Message, "Kiểm tra bộ lọc", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private void XoaTrangTimKiem()
    {
        _da_ap_dung_loc = null;
        _tim_kiem_ma.Clear();
        _tim_kiem_ten.Clear();
        _tim_kiem_mo_ta.Clear();
        _tim_kiem_ngan_sach_tu.Clear();
        _tim_kiem_ngan_sach_den.Clear();
        _tim_kiem_trang_thai.SelectedValue="";
        _tim_kiem_phong_ban.SelectedIndex = _tim_kiem_quan_ly.SelectedIndex = 0;
        _tim_kiem_bat_dau_tu.Checked = _tim_kiem_bat_dau_den.Checked = false;
        _tim_kiem_khop.SelectedIndex = 0;
        _tim_kiem_loai_tru.Checked = false;
        _nhanh_tim_kiem.Clear();
        KetXuatDanhSach(_da_luu_tam_cac_muc);
        _tim_kiem_tong_hop.Text = "Đã xóa bộ lọc, đang hiển thị toàn bộ dự án.";
    }

    private void KetXuatDanhSach(ArrayList nguon)
    {
        if (IsDisposed) return;
        _dang_cap_nhat_danh_sach = true;
        _du_an_danh_sach.BeginUpdate();
        try
        {
            _du_an_danh_sach.Items.Clear();
            foreach (object? doi_tuong in nguon)
                if (doi_tuong is DuAn muc)
                    _du_an_danh_sach.Items.Add(new ListViewItem([muc.Ma, muc.Ten, muc.TenPhongBan, muc.TenQuanLy, muc.TrangThai,
                        muc.NganSach.ToString("N2"), muc.NgayBatDau.ToString("dd/MM/yyyy"), muc.HanHoanThanh.ToString("dd/MM/yyyy"),
                        muc.NgayKetThuc?.ToString("dd/MM/yyyy") ?? "", muc.MoTa])
                    { Tag = muc });
        }
        finally { _du_an_danh_sach.EndUpdate(); _dang_cap_nhat_danh_sach = false; }
        DatLaiNhapLieu();
        _ban_ghi_nhan.Text = $"Đang hiển thị {nguon.Count} / {_da_luu_tam_cac_muc.Count} dự án.";
    }

    private static decimal? DocNganSach(TextBox du_lieu_nhap, string nhan)
    {
        return KhungTimKiemNangCao.DocSo(du_lieu_nhap,nhan);
    }

    private static DateTimePicker NgayONhap(bool tuy_chon) => new()
    {
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "dd/MM/yyyy",
        ShowCheckBox = tuy_chon
    };

    private static ComboBox LuaChonONhap() => new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private static string LuaChonMa(ComboBox o_nhap) => o_nhap.SelectedValue as string ?? "";
    private static void LienKetCacLuaChon(ComboBox o_nhap, List<MucTraCuu> cac_lua_chon)
    {
        o_nhap.DisplayMember = nameof(MucTraCuu.Ten);
        o_nhap.ValueMember = nameof(MucTraCuu.Ma);
        o_nhap.DataSource = cac_lua_chon;
        o_nhap.SelectedIndex = -1;
    }

    private static Control VoiTraCuu(ComboBox du_lieu_nhap, bool duoc_bat, Func<Task> tra_cuu)
    {
        var khung = new TableLayoutPanel { ColumnCount = 2, RowCount = 1 };
        khung.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        khung.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, duoc_bat ? 36 : 0));
        du_lieu_nhap.Dock = DockStyle.Fill;
        du_lieu_nhap.Margin = Padding.Empty;
        khung.Controls.Add(du_lieu_nhap, 0, 0);
        var nut = new Button { Text = "…", Dock = DockStyle.Fill, Visible = duoc_bat, Margin = new Padding(3, 0, 0, 0) };
        nut.Click += async (_, _) => await tra_cuu();
        khung.Controls.Add(nut, 1, 0);
        return khung;
    }

    // Tra cứu trả lựa chọn qua static dùng một lần như các màn hình nhân sự.
    private async Task TraCuuPhongBanAsync()
    {
        if (_phong_ban_dich_vu is null) return;
        using var hop_thoai = new ManHinhChonPhongBan(_phong_ban_dich_vu, await _phong_ban_dich_vu.LayDanhSachAsync());
        if (IsDisposed || hop_thoai.ShowDialog(this) != DialogResult.OK) return;
        PhongBan? da_chon = ManHinhChonPhongBan.LayLuaChon();
        if (da_chon is not null) _phong_ban.SelectedValue = da_chon.Ma;
    }

    private async Task TraCuuQuanLyAsync()
    {
        if (_nhan_vien_dich_vu is null) return;
        using var hop_thoai = new ManHinhChonNhanVien(_nhan_vien_dich_vu, await _nhan_vien_dich_vu.LayDanhSachAsync());
        if (IsDisposed || hop_thoai.ShowDialog(this) != DialogResult.OK) return;
        NhanVien? da_chon = ManHinhChonNhanVien.LayLuaChon();
        if (da_chon is not null) _quan_ly.SelectedValue = da_chon.Ma;
    }

    private enum DuAnThaoTac { Them, Sua, Xoa, TimKiem }
}
