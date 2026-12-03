using System.Collections;
using BUS;
using DAO;

namespace GUI;

/// <summary>Dự án ở bảng chính; chi tiết của dự án đang chọn ở bảng con.</summary>
public sealed class ManHinhChiTietDuAn : Form
{
    private readonly ChiTietDuAnBUS _dich_vu;
    private readonly DuAnBUS _danh_sach_du_an;
    private ArrayList _du_an_nguon = new(), _chi_tiet_nguon = new();
    private string _da_chon_du_an_ma = "", _da_chon_chi_tiet_ma = "", _tiep_theo_chi_tiet_ma = "";
    private ChiTietThaoTac _hien_tai_thao_tac = ChiTietThaoTac.Them;
    private bool _dang_xu_ly, _dang_ve;
    private BoLocChiTietDuAn? _da_ap_dung_loc;
    private readonly TableLayoutPanel _goc = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(8) };
    private readonly TableLayoutPanel _nhap_lieu_bo_cuc = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = Padding.Empty };
    private readonly KhungTimKiemNangCao _nang_cao_tim_kiem = new() { Visible = false };
    private readonly TextBox _loc_ma = new() {PlaceholderText="VD: CTDA001"};
    private readonly ComboBox _loc_trang_thai=HoTroLocGiaoDien.TaoDanhSach();
    private readonly TextBox _loc_tien_do_tu = new(), _loc_tien_do_den = new();
    private readonly TextBox _loc_phu_cap_tu = new(), _loc_phu_cap_den = new();
    private readonly TextBox _loc_thuong_tu = new(), _loc_thuong_den = new();

    private readonly Button _nut_them = TaoNut("Thêm");
    private readonly Button _nut_sua = TaoNut("Sửa");
    private readonly Button _nut_xoa = TaoNut("Xóa");
    private readonly Button _nut_tim_kiem = TaoNut("Tìm kiếm nâng cao");
    private readonly Button _nut_luu = TaoNut("Lưu chi tiết mới");
    private readonly Button _nut_moi = TaoNut("Làm mới");
    private readonly Button _nut_tai_lai = TaoNut("Tải lại");
    private readonly TextBox _du_an_tim_kiem_o_nhap = new() { Dock = DockStyle.Fill, PlaceholderText = "Tìm mã, tên hoặc trạng thái dự án..." };
    private readonly TextBox _chi_tiet_tim_kiem_o_nhap = new() { Dock = DockStyle.Fill, PlaceholderText = "Tìm mã hoặc trạng thái chi tiết..." };
    private readonly TextBox _chi_tiet_ma_o_nhap = new() { ReadOnly = true, TabStop = false };
    private readonly Label _du_an_nhan = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
    private readonly Label _che_do_nhan = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.FromArgb(24, 90, 140), AutoEllipsis = true };
    private readonly Label _trang_thai_thanh_nhan = new() { Dock = DockStyle.Fill, Padding = new Padding(8, 4, 0, 0) };
    private readonly NumericUpDown _hoan_thanh_o_nhap = SoONhap(100);
    private readonly TextBox _trang_thai_o_nhap = new() { MaxLength = 50 };
    private readonly NumericUpDown _phu_cap_o_nhap = SoONhap(9999999999999999.99m);
    private readonly NumericUpDown _thuong_o_nhap = SoONhap(9999999999999999.99m);
    private readonly TableLayoutPanel _nhap_lieu_cac_truong = new() { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 3 };
    private readonly ListView _du_an_danh_sach = TaoDanhSach();
    private readonly ListView _chi_tiet_danh_sach = TaoDanhSach();

    public ManHinhChiTietDuAn(ChiTietDuAnBUS dich_vu, DuAnBUS danh_sach_du_an)
    {
        _dich_vu = dich_vu;
        _danh_sach_du_an = danh_sach_du_an;
        Text = "Quản lý chi tiết dự án (Main–Sub)";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1100, 740);
        MinimumSize = new Size(720, 460);
        Font = new Font("Segoe UI", 9.5f);
        CauHinhDanhSachCacKhungNhin();
        TaoBoCuc();
        GanSuKienCacSuKien();
        DatLaiChiTietCacDuLieuNhap();
        Shown += async (_, _) => await ThucHienAsync(TaiLaiCotLoiAsync);
        BoCucCotBang.ApDung(this);
    }

    private static Button TaoNut(string van_ban) => new()
    {
        Text = van_ban,
        AutoSize = true,
        MinimumSize = new Size(80, 30),
        Margin = new Padding(3)
    };

    private static NumericUpDown SoONhap(decimal toi_da) => new()
    {
        Minimum = 0,
        Maximum = toi_da,
        DecimalPlaces = 2,
        ThousandsSeparator = true
    };

    private static ListView TaoDanhSach() => new()
    {
        Dock = DockStyle.Fill,
        View = View.Details,
        FullRowSelect = true,
        MultiSelect = false,
        HideSelection = false,
        GridLines = true
    };

    private void CauHinhDanhSachCacKhungNhin()
    {
        foreach (var cot in new[] { ("Mã DA", 85), ("Tên dự án", 230), ("Phòng ban", 160),
            ("Người quản lý", 160), ("Ngân sách", 135), ("Ngày bắt đầu", 110),
            ("Hạn hoàn thành", 120), ("Trạng thái", 130) })
            _du_an_danh_sach.Columns.Add(cot.Item1, cot.Item2);
        foreach (var cot in new[] { ("Mã chi tiết", 100), ("Dự án", 230), ("Tiến độ (%)", 110),
            ("Phụ cấp", 140), ("Thưởng", 140), ("Trạng thái", 150) })
            _chi_tiet_danh_sach.Columns.Add(cot.Item1, cot.Item2);
        _du_an_danh_sach.Columns[4].TextAlign = HorizontalAlignment.Right;
        for (int cot = 2; cot <= 4; cot++)
            _chi_tiet_danh_sach.Columns[cot].TextAlign = HorizontalAlignment.Right;
    }

    private void TaoBoCuc()
    {
        var goc = _goc;
        goc.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        goc.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        goc.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        goc.RowStyles.Add(new RowStyle(SizeType.Absolute, 190));
        goc.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        goc.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        var thanh_cong_cu = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        thanh_cong_cu.Controls.AddRange([_nut_them, _nut_sua, _nut_xoa, _nut_tim_kiem]);
        _nut_tim_kiem.Visible = false;
        goc.Controls.Add(thanh_cong_cu, 0, 0);

        var tim_kiem = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1 };
        tim_kiem.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 64));
        tim_kiem.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        tim_kiem.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 64));
        tim_kiem.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        tim_kiem.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        ThemTruong(tim_kiem, "Tìm DA:", _du_an_tim_kiem_o_nhap, 0, 0);
        ThemTruong(tim_kiem, "Tìm CT:", _chi_tiet_tim_kiem_o_nhap, 2, 0);
        tim_kiem.Controls.Add(_nut_tai_lai, 4, 0);
        goc.Controls.Add(tim_kiem, 0, 1);

        var chinh_nhom = new GroupBox { Text = "1. Dự án — chọn dự án để xem chi tiết", Dock = DockStyle.Fill };
        chinh_nhom.Controls.Add(_du_an_danh_sach);
        goc.Controls.Add(chinh_nhom, 0, 2);

        var nhap_lieu = _nhap_lieu_bo_cuc;
        nhap_lieu.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        nhap_lieu.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        nhap_lieu.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        nhap_lieu.Controls.Add(_che_do_nhan, 0, 0);
        _nhap_lieu_cac_truong.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125));
        _nhap_lieu_cac_truong.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _nhap_lieu_cac_truong.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125));
        _nhap_lieu_cac_truong.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        for (int dong = 0; dong < 3; dong++) _nhap_lieu_cac_truong.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / 3));
        ThemTruong(_nhap_lieu_cac_truong, "Mã chi tiết:", _chi_tiet_ma_o_nhap, 0, 0);
        ThemTruong(_nhap_lieu_cac_truong, "Dự án:", _du_an_nhan, 2, 0);
        ThemTruong(_nhap_lieu_cac_truong, "Tiến độ (%):", _hoan_thanh_o_nhap, 0, 1);
        ThemTruong(_nhap_lieu_cac_truong, "Trạng thái:", _trang_thai_o_nhap, 2, 1);
        ThemTruong(_nhap_lieu_cac_truong, "Phụ cấp (đ):", _phu_cap_o_nhap, 0, 2);
        ThemTruong(_nhap_lieu_cac_truong, "Thưởng (đ):", _thuong_o_nhap, 2, 2);
        _nang_cao_tim_kiem.ThemTruong("Mã chi tiết:", _loc_ma);
        _nang_cao_tim_kiem.ThemTruong("Trạng thái:", _loc_trang_thai);
        _nang_cao_tim_kiem.ThemTruong("Tiến độ từ/đến (%):", KhungTimKiemNangCao.TaoKhoang(_loc_tien_do_tu,_loc_tien_do_den));
        _nang_cao_tim_kiem.ThemTruong("Phụ cấp từ/đến:", KhungTimKiemNangCao.TaoKhoang(_loc_phu_cap_tu,_loc_phu_cap_den));
        _nang_cao_tim_kiem.ThemTruong("Thưởng từ/đến:", KhungTimKiemNangCao.TaoKhoang(_loc_thuong_tu,_loc_thuong_den));
        var noi_dung = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        noi_dung.Controls.Add(_nhap_lieu_cac_truong);
        noi_dung.Controls.Add(_nang_cao_tim_kiem);
        nhap_lieu.Controls.Add(noi_dung, 0, 1);
        var cac_thao_tac = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        cac_thao_tac.Controls.AddRange([_nut_luu, _nut_moi]);
        nhap_lieu.Controls.Add(cac_thao_tac, 0, 2);
        goc.Controls.Add(nhap_lieu, 0, 3);

        var con_nhom = new GroupBox { Text = "2. Chi tiết thuộc dự án đang chọn", Dock = DockStyle.Fill };
        con_nhom.Controls.Add(_chi_tiet_danh_sach);
        goc.Controls.Add(con_nhom, 0, 4);
        goc.Controls.Add(_trang_thai_thanh_nhan, 0, 5);
        Controls.Add(goc);
    }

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
            ChuyenCheDo(ChiTietThaoTac.Them);
            await ThucHienAsync(LamMoiTiepTheoMaCotLoiAsync);
        };
        _nut_sua.Click += (_, _) => ChuyenCheDo(ChiTietThaoTac.Sua);
        _nut_xoa.Click += (_, _) => ChuyenCheDo(ChiTietThaoTac.Xoa);
        _nut_tim_kiem.Click += (_, _) => ChuyenCheDo(ChiTietThaoTac.TimKiem);
        _nang_cao_tim_kiem.TimKiemDuocYeuCau += (_, _) => ApDungNangCaoLoc();
        _nang_cao_tim_kiem.XoaTrangDuocYeuCau += (_, _) =>
        {
            if (_dang_xu_ly) return;
            _da_ap_dung_loc = null;
            _nang_cao_tim_kiem.XoaTrangCacDuLieuNhap();
            _chi_tiet_tim_kiem_o_nhap.Clear();
            KetXuatCacChiTiet();
        };
        _nut_luu.Click += async (_, _) => await LuuAsync();
        _nut_tai_lai.Click += async (_, _) => await ThucHienAsync(TaiLaiCotLoiAsync);
        _nut_moi.Click += async (_, _) =>
        {
            if (_dang_xu_ly) return;
            DatLaiChiTietCacDuLieuNhap();
            if (_hien_tai_thao_tac == ChiTietThaoTac.Them) await ThucHienAsync(LamMoiTiepTheoMaCotLoiAsync);
        };
        _du_an_tim_kiem_o_nhap.TextChanged += (_, _) =>
        {
            if (!_dang_xu_ly) KetXuatDanhSachDuAn(_da_chon_du_an_ma, _da_chon_chi_tiet_ma);
        };
        _chi_tiet_tim_kiem_o_nhap.TextChanged += (_, _) =>
        {
            if (!_dang_xu_ly) KetXuatCacChiTiet(_da_chon_chi_tiet_ma);
        };
        _du_an_danh_sach.SelectedIndexChanged += (_, _) =>
        {
            if (_dang_ve || _dang_xu_ly) return;
            DatDaChonDuAn();
            DatLaiChiTietCacDuLieuNhap();
            KetXuatCacChiTiet();
        };
        _chi_tiet_danh_sach.SelectedIndexChanged += (_, _) =>
        {
            if (!_dang_ve && !_dang_xu_ly) ChonChiTiet();
        };
    }

    private void ChuyenCheDo(ChiTietThaoTac thao_tac)
    {
        if (_dang_xu_ly) return;
        _hien_tai_thao_tac = thao_tac;
        DatLaiChiTietCacDuLieuNhap(xoa_trang_lua_chon: thao_tac is ChiTietThaoTac.Them or ChiTietThaoTac.TimKiem);
        if (thao_tac is ChiTietThaoTac.Sua or ChiTietThaoTac.Xoa) ChonChiTiet();
        SuaCheDoHienThi();
    }

    private void SuaCheDoHienThi()
    {
        bool co_du_an = _da_chon_du_an_ma.Length > 0;
        bool co_chi_tiet = _da_chon_chi_tiet_ma.Length > 0;
        bool xoa_che_do = _hien_tai_thao_tac == ChiTietThaoTac.Xoa;
        bool che_do_tim = _hien_tai_thao_tac == ChiTietThaoTac.TimKiem;
        _nhap_lieu_cac_truong.Visible = !che_do_tim;
        _nang_cao_tim_kiem.Visible = che_do_tim;
        _nang_cao_tim_kiem.Enabled = !_dang_xu_ly && co_du_an;
        if (che_do_tim) _nang_cao_tim_kiem.BringToFront(); else _nhap_lieu_cac_truong.BringToFront();
        _goc.RowStyles[3].Height = che_do_tim ? _nang_cao_tim_kiem.KhungChieuCao + 28 : 190;
        _nhap_lieu_bo_cuc.RowStyles[2].Height = che_do_tim ? 0 : 40;
        _nut_moi.Visible = _nut_luu.Visible = !che_do_tim;
        _nhap_lieu_cac_truong.Enabled = !_dang_xu_ly && co_du_an && (_hien_tai_thao_tac == ChiTietThaoTac.Them || co_chi_tiet);
        _trang_thai_o_nhap.ReadOnly = xoa_che_do;
        foreach (var du_lieu_nhap in new[] { _hoan_thanh_o_nhap, _phu_cap_o_nhap, _thuong_o_nhap })
        {
            du_lieu_nhap.ReadOnly = xoa_che_do;
            du_lieu_nhap.Enabled = !xoa_che_do;
        }
        _nut_luu.Enabled = !_dang_xu_ly && co_du_an && (_hien_tai_thao_tac == ChiTietThaoTac.Them || co_chi_tiet);
        _nut_luu.Text = _hien_tai_thao_tac switch
        {
            ChiTietThaoTac.Sua => "Lưu thay đổi",
            ChiTietThaoTac.Xoa => "Xác nhận xóa",
            _ => "Lưu chi tiết mới"
        };
        _nut_tai_lai.Enabled = _nut_moi.Enabled = _du_an_danh_sach.Enabled = _chi_tiet_danh_sach.Enabled = !_dang_xu_ly;
        _du_an_tim_kiem_o_nhap.Enabled = _chi_tiet_tim_kiem_o_nhap.Enabled = !_dang_xu_ly;
        _che_do_nhan.Text = !co_du_an ? "Chọn dự án ở bảng trên trước khi thao tác chi tiết."
            : _hien_tai_thao_tac switch
            {
                ChiTietThaoTac.Sua => co_chi_tiet ? $"Sửa chi tiết [{_da_chon_chi_tiet_ma}]" : "Sửa: chọn chi tiết trong bảng dưới",
                ChiTietThaoTac.Xoa => co_chi_tiet ? $"Xóa chi tiết [{_da_chon_chi_tiet_ma}]" : "Xóa: chọn chi tiết trong bảng dưới",
                ChiTietThaoTac.TimKiem => $"Tìm kiếm chi tiết thuộc dự án {_da_chon_du_an_ma}",
                _ => "Thêm chi tiết mới cho dự án đang chọn"
            };
        Button dang_hoat_dong = _hien_tai_thao_tac switch { ChiTietThaoTac.Sua => _nut_sua, ChiTietThaoTac.Xoa => _nut_xoa, ChiTietThaoTac.TimKiem => _nut_tim_kiem, _ => _nut_them };
        foreach (Button nut in new[] { _nut_them, _nut_sua, _nut_xoa, _nut_tim_kiem })
        {
            Color mau = ReferenceEquals(nut, dang_hoat_dong) ? Color.FromArgb(22, 128, 96) : Color.FromArgb(44, 85, 119);
            nut.FlatStyle = FlatStyle.Flat;
            nut.FlatAppearance.BorderSize = 0;
            nut.UseVisualStyleBackColor = false;
            nut.BackColor = mau;
            nut.ForeColor = Color.White;
            nut.FlatAppearance.MouseOverBackColor = ControlPaint.Light(mau, .12f);
            nut.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(mau, .12f);
        }
    }

    private void DatLaiChiTietCacDuLieuNhap(bool xoa_trang_lua_chon = true)
    {
        _da_chon_chi_tiet_ma = "";
        _chi_tiet_ma_o_nhap.Text = _hien_tai_thao_tac == ChiTietThaoTac.Them ? _tiep_theo_chi_tiet_ma : "";
        _hoan_thanh_o_nhap.Value = _phu_cap_o_nhap.Value = _thuong_o_nhap.Value = 0;
        _trang_thai_o_nhap.Text = "Chưa bắt đầu";
        if (xoa_trang_lua_chon)
        {
            _dang_ve = true;
            try { _chi_tiet_danh_sach.SelectedItems.Clear(); }
            finally { _dang_ve = false; }
        }
        SuaCheDoHienThi();
    }

    private void DatDaChonDuAn()
    {
        var du_an = _du_an_danh_sach.SelectedItems.Count == 1 ? _du_an_danh_sach.SelectedItems[0].Tag as DuAn : null;
        _da_chon_du_an_ma = du_an?.Ma ?? "";
        _du_an_nhan.Text = du_an is null ? "Chưa chọn dự án" : $"{du_an.Ma} - {du_an.Ten}";
    }

    private void ChonChiTiet()
    {
        if (_hien_tai_thao_tac is ChiTietThaoTac.Them or ChiTietThaoTac.TimKiem) return;
        if (_chi_tiet_danh_sach.SelectedItems.Count != 1 || _chi_tiet_danh_sach.SelectedItems[0].Tag is not ChiTietDuAn chi_tiet)
        {
            DatLaiChiTietCacDuLieuNhap(xoa_trang_lua_chon: false);
            return;
        }
        _da_chon_chi_tiet_ma = chi_tiet.Ma;
        _chi_tiet_ma_o_nhap.Text = chi_tiet.Ma;
        _hoan_thanh_o_nhap.Value = chi_tiet.PhanTramHoanThanh;
        _trang_thai_o_nhap.Text = chi_tiet.TrangThai;
        _phu_cap_o_nhap.Value = chi_tiet.PhuCap;
        _thuong_o_nhap.Value = chi_tiet.Thuong;
        SuaCheDoHienThi();
    }

    private async Task TaiLaiCotLoiAsync()
    {
        var danh_sach_du_an = await _danh_sach_du_an.LayDanhSachAsync();
        var cac_chi_tiet = await _dich_vu.LayDanhSachAsync();
        string ma_tiep_theo = _hien_tai_thao_tac == ChiTietThaoTac.Them ? await _dich_vu.XemMaTiepTheoAsync() : _tiep_theo_chi_tiet_ma;
        if (IsDisposed) return;
        _du_an_nguon = new ArrayList(danh_sach_du_an);
        _chi_tiet_nguon = new ArrayList(cac_chi_tiet);
        HoTroLocGiaoDien.Nap(_loc_trang_thai,cac_chi_tiet.Select(m=>m.TrangThai));
        _tiep_theo_chi_tiet_ma = ma_tiep_theo;
        KetXuatDanhSachDuAn(_da_chon_du_an_ma, _da_chon_chi_tiet_ma);
    }

    private async Task LamMoiTiepTheoMaCotLoiAsync()
    {
        string ma_tiep_theo = await _dich_vu.XemMaTiepTheoAsync();
        if (IsDisposed) return;
        _tiep_theo_chi_tiet_ma = ma_tiep_theo;
        if (_hien_tai_thao_tac == ChiTietThaoTac.Them) _chi_tiet_ma_o_nhap.Text = ma_tiep_theo;
    }

    private void KetXuatDanhSachDuAn(string du_an_ma, string chi_tiet_ma)
    {
        _dang_ve = true;
        _du_an_danh_sach.BeginUpdate();
        try
        {
            _du_an_danh_sach.Items.Clear();
            foreach (DuAn du_an in _danh_sach_du_an.TimKiem(_du_an_nguon, _du_an_tim_kiem_o_nhap.Text))
            {
                var dong = new ListViewItem([du_an.Ma, du_an.Ten, du_an.TenPhongBan, du_an.TenQuanLy,
                    du_an.NganSach.ToString("N2"), du_an.NgayBatDau.ToString("dd/MM/yyyy"),
                    du_an.HanHoanThanh.ToString("dd/MM/yyyy"), du_an.TrangThai])
                { Tag = du_an };
                _du_an_danh_sach.Items.Add(dong);
                dong.Selected = du_an.Ma == du_an_ma;
            }
        }
        finally { _du_an_danh_sach.EndUpdate(); _dang_ve = false; }
        DatDaChonDuAn();
        KetXuatCacChiTiet(_da_chon_du_an_ma == du_an_ma ? chi_tiet_ma : "");
    }

    private void KetXuatCacChiTiet(string chi_tiet_ma = "")
    {
        _dang_ve = true;
        _chi_tiet_danh_sach.BeginUpdate();
        try
        {
            _chi_tiet_danh_sach.Items.Clear();
            var nguon = _da_ap_dung_loc is null ? _chi_tiet_nguon : new ArrayList(_dich_vu.TimKiemTheoBoLoc(_chi_tiet_nguon, _da_chon_du_an_ma, _da_ap_dung_loc));
            foreach (ChiTietDuAn chi_tiet in _dich_vu.TimTheoDuAn(nguon, _da_chon_du_an_ma, _chi_tiet_tim_kiem_o_nhap.Text))
            {
                var dong = new ListViewItem([chi_tiet.Ma, chi_tiet.TenDuAn, chi_tiet.PhanTramHoanThanh.ToString("N2"),
                    chi_tiet.PhuCap.ToString("N2"), chi_tiet.Thuong.ToString("N2"), chi_tiet.TrangThai])
                { Tag = chi_tiet };
                _chi_tiet_danh_sach.Items.Add(dong);
                dong.Selected = _hien_tai_thao_tac is ChiTietThaoTac.Sua or ChiTietThaoTac.Xoa && chi_tiet.Ma == chi_tiet_ma;
            }
        }
        finally { _chi_tiet_danh_sach.EndUpdate(); _dang_ve = false; }
        DatLaiChiTietCacDuLieuNhap(xoa_trang_lua_chon: false);
        ChonChiTiet();
        _trang_thai_thanh_nhan.Text = _da_chon_du_an_ma.Length == 0 ? "Chọn dự án ở bảng trên để xem chi tiết."
            : $"Dự án {_da_chon_du_an_ma}: {_chi_tiet_danh_sach.Items.Count} chi tiết.";
    }

    private async Task LuuAsync()
    {
        if (_hien_tai_thao_tac == ChiTietThaoTac.TimKiem) return;
        if (_dang_xu_ly || _da_chon_du_an_ma.Length == 0) return;
        if (_hien_tai_thao_tac != ChiTietThaoTac.Them && _da_chon_chi_tiet_ma.Length == 0) return;
        if (_hien_tai_thao_tac == ChiTietThaoTac.Xoa && MessageBox.Show(this,
            $"Xóa chi tiết {_da_chon_chi_tiet_ma} của dự án {_da_chon_du_an_ma}?", "Xác nhận xóa",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        await ThucHienAsync(async () =>
        {
            bool dang_them = _hien_tai_thao_tac == ChiTietThaoTac.Them;
            bool dang_xoa = _hien_tai_thao_tac == ChiTietThaoTac.Xoa;
            string da_luu_ma = _da_chon_chi_tiet_ma;
            if (dang_xoa) await _dich_vu.XoaAsync(da_luu_ma);
            else da_luu_ma = await _dich_vu.LuuAsync(new ChiTietDuAn
            {
                Ma = dang_them ? "" : _da_chon_chi_tiet_ma,
                MaDuAn = _da_chon_du_an_ma,
                PhanTramHoanThanh = _hoan_thanh_o_nhap.Value,
                TrangThai = _trang_thai_o_nhap.Text,
                PhuCap = _phu_cap_o_nhap.Value,
                Thuong = _thuong_o_nhap.Value
            });
            _da_chon_chi_tiet_ma = dang_xoa ? "" : da_luu_ma;
            try { await TaiLaiCotLoiAsync(); }
            catch
            {
                // Nếu INSERT đã thành công mà tải lại lỗi, không tạo trùng khi bấm Lưu lần nữa.
                if (dang_them)
                {
                    _hien_tai_thao_tac = ChiTietThaoTac.Sua;
                    _da_chon_chi_tiet_ma = da_luu_ma;
                    _chi_tiet_ma_o_nhap.Text = da_luu_ma;
                }
                throw;
            }
            _trang_thai_thanh_nhan.Text = dang_xoa ? $"Đã xóa chi tiết {da_luu_ma}."
                : $"Đã lưu chi tiết {da_luu_ma} cho dự án {_da_chon_du_an_ma}.";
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
            if (!IsDisposed) MessageBox.Show(this, ex.Message, "Chi tiết dự án", MessageBoxButtons.OK,
                ex is ArgumentException or InvalidOperationException ? MessageBoxIcon.Warning : MessageBoxIcon.Error);
        }
        finally
        {
            _dang_xu_ly = false;
            if (!IsDisposed) { UseWaitCursor = false; SuaCheDoHienThi(); }
        }
    }

    private void ApDungNangCaoLoc()
    {
        if (_dang_xu_ly || _da_chon_du_an_ma.Length == 0) return;
        try
        {
            var loc = new BoLocChiTietDuAn
            {
                Ma = _loc_ma.Text,
                TrangThai = HoTroLocGiaoDien.GiaTri(_loc_trang_thai),LuaChonChinhXac=true,
                TienDoTu = KhungTimKiemNangCao.DocSo(_loc_tien_do_tu, "Tiến độ từ"),
                TienDoDen = KhungTimKiemNangCao.DocSo(_loc_tien_do_den, "Tiến độ đến"),
                PhuCapTu = KhungTimKiemNangCao.DocSo(_loc_phu_cap_tu, "Phụ cấp từ"),
                PhuCapDen = KhungTimKiemNangCao.DocSo(_loc_phu_cap_den, "Phụ cấp đến"),
                ThuongTu = KhungTimKiemNangCao.DocSo(_loc_thuong_tu, "Thưởng từ"),
                ThuongDen = KhungTimKiemNangCao.DocSo(_loc_thuong_den, "Thưởng đến"),
                KhopBatKy = _nang_cao_tim_kiem.KhopBatKy,
                LoaiTruKetQuaKhop = _nang_cao_tim_kiem.LoaiTruKetQuaKhop
            };
            _ = _dich_vu.TimKiemTheoBoLoc(_chi_tiet_nguon, _da_chon_du_an_ma, loc);
            _da_ap_dung_loc = loc;
            _chi_tiet_tim_kiem_o_nhap.Clear();
            KetXuatCacChiTiet();
        }
        catch (ArgumentException ex) { MessageBox.Show(this, ex.Message, "Kiểm tra bộ lọc", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private enum ChiTietThaoTac { Them, Sua, Xoa, TimKiem }
}
