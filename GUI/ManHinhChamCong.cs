using System.Collections;
using BUS;
using DAO;

namespace GUI;

// Hai bảng Main–Sub: trạng thái ở trên, các bản chấm công của trạng thái đó ở dưới.
public sealed class ManHinhChamCong : Form
{
    private readonly ChamCongBUS _cham_cong_dich_vu;
    private readonly TrangThaiChamCongBUS _trang_thai_dich_vu;
    private readonly NhanVienBUS _nhan_vien_dich_vu;
    private readonly ThamSoHeThongBUS? _tham_so_dich_vu;
    private ArrayList _cac_trang_thai = new(), _cac_ban_ghi = new();
    private BoLocChamCong? _da_ap_dung_loc;
    private ChamCongThaoTac _hien_tai_thao_tac = ChamCongThaoTac.Them;
    private string _da_chon_trang_thai_ma = "", _dang_sua_ban_ghi_ma = "", _nhan_vien_ma = "", _tiep_theo_ma = "", _tham_so_van_ban = "";
    private bool _dang_xu_ly, _dang_ve;
    private readonly TableLayoutPanel _bo_cuc = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(8) };
    private readonly TableLayoutPanel _nhap_lieu_bo_cuc = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Margin = Padding.Empty };
    private readonly TableLayoutPanel _nhap_lieu_cac_truong = new() { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 3, Margin = Padding.Empty };
    private readonly KhungTimKiemNangCao _nang_cao_tim_kiem = new() { Visible = false };
    private readonly ListView _trang_thai_danh_sach = TaoDanhSach(), _cham_cong_danh_sach = TaoDanhSach();
    private readonly TextBox _trang_thai_tim_kiem = new() { Dock = DockStyle.Fill, PlaceholderText = "Tìm mã, tên hoặc mô tả trạng thái..." };
    private readonly TextBox _ban_ghi_tim_kiem = new() { Dock = DockStyle.Fill, PlaceholderText = "Tìm mã, nhân viên hoặc ngày..." };
    private readonly TextBox _ma_o_nhap = new() { ReadOnly = true, TabStop = false };
    private readonly TextBox _nhan_vien_ten = new() { ReadOnly = true }, _trang_thai_ten = new() { ReadOnly = true };
    private readonly DateTimePicker _lam_viec_ngay = NgayONhap(false), _kiem_tra_trong = GioONhap(), _kiem_tra_ra = GioONhap();
    private readonly TextBox _loc_ma = new() {PlaceholderText="VD: CC001"};
    private readonly ComboBox _loc_nhan_vien=HoTroLocGiaoDien.TaoDanhSach();
    private readonly DateTimePicker _loc_tu = NgayONhap(true), _loc_den = NgayONhap(true);
    private readonly Label _che_do_nhan = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.FromArgb(24, 90, 140), AutoEllipsis = true };
    private readonly Label _thong_bao_nhan = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
    private readonly Button _nut_them = TaoNut("Thêm"), _nut_sua = TaoNut("Sửa"),
        _nut_xoa = TaoNut("Xóa"), _nut_tim_kiem = TaoNut("Tìm kiếm nâng cao"),
        _nut_luu = TaoNut("Lưu chấm công mới"), _nut_moi = TaoNut("Làm mới"),
        _nut_tai_lai = TaoNut("Tải lại"), _nut_cac_trang_thai = TaoNut("Quản lý trạng thái"),
        _nut_nhan_vien = TaoNut("…");

    public ManHinhChamCong(ChamCongBUS cham_cong_dich_vu, TrangThaiChamCongBUS trang_thai_dich_vu,
        NhanVienBUS nhan_vien_dich_vu, ThamSoHeThongBUS? tham_so_dich_vu = null)
    {
        _cham_cong_dich_vu = cham_cong_dich_vu;
        _trang_thai_dich_vu = trang_thai_dich_vu;
        _nhan_vien_dich_vu = nhan_vien_dich_vu;
        _tham_so_dich_vu = tham_so_dich_vu;
        Text = "Quản lý chấm công ngày";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1100, 740);
        MinimumSize = new Size(720, 460);
        Font = new Font("Segoe UI", 9.5f);
        _trang_thai_danh_sach.Columns.Add("Mã trạng thái", 115);
        _trang_thai_danh_sach.Columns.Add("Trạng thái", 230);
        _trang_thai_danh_sach.Columns.Add("Mô tả", 500);
        foreach (var cot in new[] { ("Mã chấm công", 110), ("Nhân viên", 245), ("Ngày", 110),
            ("Giờ vào", 95), ("Giờ ra", 95), ("Trạng thái khi lưu", 190) })
            _cham_cong_danh_sach.Columns.Add(cot.Item1, cot.Item2);
        TaoBoCuc();
        GanSuKienCacSuKien();
        _loc_tu.Checked = _loc_den.Checked = false;
        DatLaiNhapLieu();
        Shown += async (_, _) => await ThucHienAsync(TaiLaiCotLoiAsync);
        FormClosing += (_, tham_so) => tham_so.Cancel = _dang_xu_ly;
        BoCucCotBang.ApDung(this);
    }

    private void TaoBoCuc()
    {
        _bo_cuc.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        _bo_cuc.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        _bo_cuc.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        _bo_cuc.RowStyles.Add(new RowStyle(SizeType.Absolute, 220));
        _bo_cuc.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        _bo_cuc.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        var cac_che_do = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        cac_che_do.Controls.AddRange([_nut_them, _nut_sua, _nut_xoa, _nut_tim_kiem]);
        _bo_cuc.Controls.Add(cac_che_do, 0, 0);
        var trang_thai_cac_thao_tac = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1 };
        trang_thai_cac_thao_tac.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
        trang_thai_cac_thao_tac.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        trang_thai_cac_thao_tac.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        trang_thai_cac_thao_tac.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        ThemTruong(trang_thai_cac_thao_tac, "Tìm trạng thái:", _trang_thai_tim_kiem, 0, 0);
        trang_thai_cac_thao_tac.Controls.Add(_nut_tai_lai, 2, 0);
        trang_thai_cac_thao_tac.Controls.Add(_nut_cac_trang_thai, 3, 0);
        _bo_cuc.Controls.Add(trang_thai_cac_thao_tac, 0, 1);
        var trang_thai_nhom = new GroupBox { Text = "1. Trạng thái chấm công — chọn trạng thái để xem dữ liệu", Dock = DockStyle.Fill };
        trang_thai_nhom.Controls.Add(_trang_thai_danh_sach);
        _bo_cuc.Controls.Add(trang_thai_nhom, 0, 2);

        _nhap_lieu_bo_cuc.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        _nhap_lieu_bo_cuc.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _nhap_lieu_bo_cuc.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        _nhap_lieu_bo_cuc.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        _nhap_lieu_bo_cuc.Controls.Add(_che_do_nhan, 0, 0);
        _nhap_lieu_cac_truong.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        _nhap_lieu_cac_truong.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _nhap_lieu_cac_truong.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        _nhap_lieu_cac_truong.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        for (int dong = 0; dong < 3; dong++) _nhap_lieu_cac_truong.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / 3));
        var nhan_vien_truong = new TableLayoutPanel { ColumnCount = 2, RowCount = 1 };
        nhan_vien_truong.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        nhan_vien_truong.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 40));
        _nhan_vien_ten.Dock = DockStyle.Fill;
        _nhan_vien_ten.Margin = Padding.Empty;
        _nut_nhan_vien.Dock = DockStyle.Fill;
        _nut_nhan_vien.Text = "...";
        _nut_nhan_vien.AutoSize = false;
        _nut_nhan_vien.MinimumSize = Size.Empty;
        nhan_vien_truong.Controls.Add(_nhan_vien_ten, 0, 0);
        nhan_vien_truong.Controls.Add(_nut_nhan_vien, 1, 0);
        ThemTruong(_nhap_lieu_cac_truong, "Mã chấm công:", _ma_o_nhap, 0, 0);
        ThemTruong(_nhap_lieu_cac_truong, "Nhân viên:", nhan_vien_truong, 2, 0);
        ThemTruong(_nhap_lieu_cac_truong, "Ngày chấm công:", _lam_viec_ngay, 0, 1);
        ThemTruong(_nhap_lieu_cac_truong, "Giờ vào:", _kiem_tra_trong, 2, 1);
        ThemTruong(_nhap_lieu_cac_truong, "Giờ ra:", _kiem_tra_ra, 0, 2);
        ThemTruong(_nhap_lieu_cac_truong, "Trạng thái:", _trang_thai_ten, 2, 2);
        _nang_cao_tim_kiem.ThemTruong("Mã chấm công:", _loc_ma);
        _nang_cao_tim_kiem.ThemTruong("Nhân viên:", _loc_nhan_vien);
        _nang_cao_tim_kiem.ThemTruong("Chấm công từ/đến:", KhungTimKiemNangCao.TaoKhoang(_loc_tu,_loc_den));
        var noi_dung = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        noi_dung.Controls.Add(_nhap_lieu_cac_truong);
        noi_dung.Controls.Add(_nang_cao_tim_kiem);
        _nhap_lieu_bo_cuc.Controls.Add(noi_dung, 0, 1);
        var cac_thao_tac = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        cac_thao_tac.Controls.AddRange([_nut_luu, _nut_moi]);
        _nhap_lieu_bo_cuc.Controls.Add(cac_thao_tac, 0, 2);
        var nhanh = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        nhanh.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        nhanh.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ThemTruong(nhanh, "Tìm nhanh:", _ban_ghi_tim_kiem, 0, 0);
        _nhap_lieu_bo_cuc.Controls.Add(nhanh, 0, 3);
        _bo_cuc.Controls.Add(_nhap_lieu_bo_cuc, 0, 3);
        var cac_ban_ghi_nhom = new GroupBox { Text = "2. Chấm công thuộc trạng thái đang chọn", Dock = DockStyle.Fill };
        cac_ban_ghi_nhom.Controls.Add(_cham_cong_danh_sach);
        _bo_cuc.Controls.Add(cac_ban_ghi_nhom, 0, 4);
        _bo_cuc.Controls.Add(_thong_bao_nhan, 0, 5);
        Controls.Add(_bo_cuc);
    }

    private void GanSuKienCacSuKien()
    {
        _nut_them.Click += async (_, _) =>
        {
            if (_dang_xu_ly) return;
            ChuyenCheDo(ChamCongThaoTac.Them);
            await ThucHienAsync(LamMoiTiepTheoMaCotLoiAsync);
        };
        _nut_sua.Click += (_, _) => ChuyenCheDo(ChamCongThaoTac.Sua);
        _nut_xoa.Click += (_, _) => ChuyenCheDo(ChamCongThaoTac.Xoa);
        _nut_tim_kiem.Click += (_, _) => ChuyenCheDo(ChamCongThaoTac.TimKiem);
        _nut_luu.Click += async (_, _) => await LuuAsync();
        _nut_tai_lai.Click += async (_, _) => await ThucHienAsync(TaiLaiCotLoiAsync);
        _nut_moi.Click += async (_, _) =>
        {
            if (_dang_xu_ly) return;
            DatLaiNhapLieu();
            if (_hien_tai_thao_tac == ChamCongThaoTac.Them) await ThucHienAsync(LamMoiTiepTheoMaCotLoiAsync);
        };
        _nut_nhan_vien.Click += async (_, _) => await ThucHienAsync(ChonNhanVienCotLoiAsync);
        _nut_cac_trang_thai.Click += async (_, _) => await ThucHienAsync(async () =>
        {
            using var man_hinh = new ManHinhTrangThaiChamCong(_trang_thai_dich_vu);
            man_hinh.ShowDialog(this);
            await TaiLaiCotLoiAsync();
        });
        _trang_thai_tim_kiem.TextChanged += (_, _) => { if (!_dang_xu_ly) KetXuatCacTrangThai(_da_chon_trang_thai_ma, _dang_sua_ban_ghi_ma); };
        _ban_ghi_tim_kiem.TextChanged += (_, _) => { if (!_dang_xu_ly) KetXuatCacBanGhi(); };
        _trang_thai_danh_sach.SelectedIndexChanged += (_, _) =>
        {
            if (_dang_ve || _dang_xu_ly) return;
            DatDaChonTrangThai();
            KetXuatCacBanGhi();
        };
        _cham_cong_danh_sach.SelectedIndexChanged += (_, _) => { if (!_dang_ve && !_dang_xu_ly) ChonBanGhi(); };
        _nang_cao_tim_kiem.TimKiemDuocYeuCau += (_, _) => ApDungNangCaoLoc();
        _nang_cao_tim_kiem.XoaTrangDuocYeuCau += (_, _) =>
        {
            if (_dang_xu_ly) return;
            _da_ap_dung_loc = null;
            _nang_cao_tim_kiem.XoaTrangCacDuLieuNhap();
            _ban_ghi_tim_kiem.Clear();
            KetXuatCacBanGhi();
        };
    }

    private void ChuyenCheDo(ChamCongThaoTac thao_tac)
    {
        if (_dang_xu_ly) return;
        _hien_tai_thao_tac = thao_tac;
        DatLaiNhapLieu(xoa_trang_lua_chon: thao_tac is ChamCongThaoTac.Them or ChamCongThaoTac.TimKiem);
        if (thao_tac is ChamCongThaoTac.Sua or ChamCongThaoTac.Xoa) ChonBanGhi();
    }

    private void SuaCheDoHienThi()
    {
        bool che_do_tim = _hien_tai_thao_tac == ChamCongThaoTac.TimKiem;
        bool xoa_che_do = _hien_tai_thao_tac == ChamCongThaoTac.Xoa;
        bool co_trang_thai = _da_chon_trang_thai_ma.Length > 0;
        bool co_ban_ghi = _dang_sua_ban_ghi_ma.Length > 0;
        _nang_cao_tim_kiem.Visible = che_do_tim;
        _nhap_lieu_cac_truong.Visible = !che_do_tim;
        if (che_do_tim) _nang_cao_tim_kiem.BringToFront(); else _nhap_lieu_cac_truong.BringToFront();
        _nang_cao_tim_kiem.Enabled = !_dang_xu_ly && co_trang_thai;
        _nhap_lieu_cac_truong.Enabled = !_dang_xu_ly && co_trang_thai && (_hien_tai_thao_tac == ChamCongThaoTac.Them || co_ban_ghi);
        _lam_viec_ngay.Enabled = _kiem_tra_trong.Enabled = _kiem_tra_ra.Enabled = _nut_nhan_vien.Enabled = !xoa_che_do;
        _bo_cuc.RowStyles[3].Height = che_do_tim ? _nang_cao_tim_kiem.KhungChieuCao + 64 : 220;
        _nhap_lieu_bo_cuc.RowStyles[2].Height = che_do_tim ? 0 : 40;
        _nut_luu.Visible = _nut_moi.Visible = !che_do_tim;
        _nut_luu.Enabled = !_dang_xu_ly && co_trang_thai && (_hien_tai_thao_tac == ChamCongThaoTac.Them || co_ban_ghi);
        _nut_moi.Enabled = _nut_tai_lai.Enabled = _nut_cac_trang_thai.Enabled = _trang_thai_danh_sach.Enabled = _cham_cong_danh_sach.Enabled = !_dang_xu_ly;
        _trang_thai_tim_kiem.Enabled = _ban_ghi_tim_kiem.Enabled = !_dang_xu_ly;
        _nut_luu.Text = _hien_tai_thao_tac switch { ChamCongThaoTac.Sua => "Lưu thay đổi", ChamCongThaoTac.Xoa => "Xác nhận xóa", _ => "Lưu chấm công mới" };
        _che_do_nhan.Text = !co_trang_thai ? "Chọn trạng thái chấm công ở bảng trên." : _hien_tai_thao_tac switch
        {
            ChamCongThaoTac.Sua => co_ban_ghi ? $"Sửa chấm công [{_dang_sua_ban_ghi_ma}]" : "Sửa: chọn bản chấm công trong bảng dưới",
            ChamCongThaoTac.Xoa => co_ban_ghi ? $"Xóa chấm công [{_dang_sua_ban_ghi_ma}]" : "Xóa: chọn bản chấm công trong bảng dưới",
            ChamCongThaoTac.TimKiem => $"Tìm kiếm chấm công thuộc trạng thái {_da_chon_trang_thai_ma}",
            _ => "Thêm chấm công mới"
        };
        Button dang_hoat_dong = _hien_tai_thao_tac switch { ChamCongThaoTac.Sua => _nut_sua, ChamCongThaoTac.Xoa => _nut_xoa, ChamCongThaoTac.TimKiem => _nut_tim_kiem, _ => _nut_them };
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

    private void DatLaiNhapLieu(bool xoa_trang_lua_chon = true)
    {
        _dang_sua_ban_ghi_ma = _nhan_vien_ma = "";
        _ma_o_nhap.Text = _hien_tai_thao_tac == ChamCongThaoTac.Them ? _tiep_theo_ma : "";
        _nhan_vien_ten.Clear();
        _lam_viec_ngay.Value = DateTime.Today;
        _kiem_tra_trong.Value = _kiem_tra_ra.Value = DateTime.Today;
        if (xoa_trang_lua_chon)
        {
            _dang_ve = true;
            try { _cham_cong_danh_sach.SelectedItems.Clear(); }
            finally { _dang_ve = false; }
        }
        SuaCheDoHienThi();
    }

    private void DatDaChonTrangThai()
    {
        var trang_thai = _trang_thai_danh_sach.SelectedItems.Count == 1 ? _trang_thai_danh_sach.SelectedItems[0].Tag as TrangThaiChamCong : null;
        _da_chon_trang_thai_ma = trang_thai?.Ma ?? "";
        _trang_thai_ten.Text = trang_thai?.ChamCongTrangThai ?? "";
    }

    private void ChonBanGhi()
    {
        if (_hien_tai_thao_tac is ChamCongThaoTac.Them or ChamCongThaoTac.TimKiem) return;
        if (_cham_cong_danh_sach.SelectedItems.Count != 1 || _cham_cong_danh_sach.SelectedItems[0].Tag is not ChamCong ban_ghi)
        {
            DatLaiNhapLieu(xoa_trang_lua_chon: false);
            return;
        }
        _dang_sua_ban_ghi_ma = ban_ghi.Ma;
        _ma_o_nhap.Text = ban_ghi.Ma;
        _nhan_vien_ma = ban_ghi.MaNhanVien;
        _nhan_vien_ten.Text = $"{ban_ghi.MaNhanVien} - {ban_ghi.TenNhanVien}";
        _lam_viec_ngay.Value = ban_ghi.NgayLamViec;
        _kiem_tra_trong.Value = DateTime.Today.Add(ban_ghi.GioVao);
        _kiem_tra_ra.Value = DateTime.Today.Add(ban_ghi.GioRa);
        SuaCheDoHienThi();
    }

    private async Task TaiLaiCotLoiAsync()
    {
        if (_tham_so_dich_vu is not null)
        {
            int cac_ngay = await _tham_so_dich_vu.LayGiaTriNguyenAsync("STANDARD_WORK_DAYS", 26);
            decimal gio = await _tham_so_dich_vu.LayGiaTriThapPhanAsync("STANDARD_WORK_HOURS", 8m);
            _tham_so_van_ban = $"Công chuẩn: {cac_ngay} ngày/tháng, {gio:0.##} giờ/ngày";
        }
        var cac_trang_thai = await _trang_thai_dich_vu.LayDanhSachAsync();
        var cac_ban_ghi = await _cham_cong_dich_vu.LayDanhSachAsync();
        string ma_tiep_theo = _hien_tai_thao_tac == ChamCongThaoTac.Them ? await _cham_cong_dich_vu.XemMaTiepTheoAsync() : _tiep_theo_ma;
        if (IsDisposed) return;
        _cac_trang_thai = new ArrayList(cac_trang_thai);
        _cac_ban_ghi = new ArrayList(cac_ban_ghi);
        HoTroLocGiaoDien.NapTraCuu(_loc_nhan_vien,cac_ban_ghi.Select(m=>new MucTraCuu {Ma=m.MaNhanVien,Ten=m.TenNhanVien}));
        _tiep_theo_ma = ma_tiep_theo;
        KetXuatCacTrangThai(_da_chon_trang_thai_ma, _dang_sua_ban_ghi_ma);
    }

    private async Task LamMoiTiepTheoMaCotLoiAsync()
    {
        string ma_tiep_theo = await _cham_cong_dich_vu.XemMaTiepTheoAsync();
        if (IsDisposed) return;
        _tiep_theo_ma = ma_tiep_theo;
        if (_hien_tai_thao_tac == ChamCongThaoTac.Them) _ma_o_nhap.Text = ma_tiep_theo;
    }

    private void KetXuatCacTrangThai(string trang_thai_ma, string ban_ghi_ma)
    {
        _dang_ve = true;
        _trang_thai_danh_sach.BeginUpdate();
        try
        {
            _trang_thai_danh_sach.Items.Clear();
            ListViewItem? da_chon = null;
            foreach (TrangThaiChamCong trang_thai in _trang_thai_dich_vu.TimKiem(_cac_trang_thai, _trang_thai_tim_kiem.Text))
            {
                var dong = new ListViewItem([trang_thai.Ma, trang_thai.ChamCongTrangThai, trang_thai.MoTa]) { Tag = trang_thai };
                _trang_thai_danh_sach.Items.Add(dong);
                if (trang_thai.Ma == trang_thai_ma) da_chon = dong;
            }
            da_chon ??= _trang_thai_danh_sach.Items.Count > 0 ? _trang_thai_danh_sach.Items[0] : null;
            if (da_chon is not null) da_chon.Selected = true;
        }
        finally { _trang_thai_danh_sach.EndUpdate(); _dang_ve = false; }
        DatDaChonTrangThai();
        KetXuatCacBanGhi(_da_chon_trang_thai_ma == trang_thai_ma ? ban_ghi_ma : "");
    }

    private void KetXuatCacBanGhi(string ban_ghi_ma = "")
    {
        _dang_ve = true;
        _cham_cong_danh_sach.BeginUpdate();
        try
        {
            _cham_cong_danh_sach.Items.Clear();
            var nguon = _da_ap_dung_loc is null ? _cac_ban_ghi
                : new ArrayList(_cham_cong_dich_vu.TimKiemTheoBoLoc(_cac_ban_ghi, _da_chon_trang_thai_ma, _da_ap_dung_loc));
            foreach (ChamCong ban_ghi in _cham_cong_dich_vu.TimKiem(nguon, _da_chon_trang_thai_ma, _ban_ghi_tim_kiem.Text))
            {
                var dong = new ListViewItem([ban_ghi.Ma, $"{ban_ghi.MaNhanVien} - {ban_ghi.TenNhanVien}",
                    ban_ghi.NgayLamViec.ToString("dd/MM/yyyy"), ban_ghi.GioVao.ToString(@"hh\:mm\:ss"),
                    ban_ghi.GioRa.ToString(@"hh\:mm\:ss"), ban_ghi.ChamCongTrangThai])
                { Tag = ban_ghi };
                _cham_cong_danh_sach.Items.Add(dong);
                dong.Selected = _hien_tai_thao_tac is ChamCongThaoTac.Sua or ChamCongThaoTac.Xoa && ban_ghi.Ma == ban_ghi_ma;
            }
        }
        finally { _cham_cong_danh_sach.EndUpdate(); _dang_ve = false; }
        DatLaiNhapLieu(xoa_trang_lua_chon: false);
        ChonBanGhi();
        _thong_bao_nhan.Text = $"Trạng thái {_da_chon_trang_thai_ma}: {_cham_cong_danh_sach.Items.Count} bản chấm công. {_tham_so_van_ban}";
    }

    private async Task ChonNhanVienCotLoiAsync()
    {
        using var man_hinh = new ManHinhChonNhanVien(_nhan_vien_dich_vu, await _nhan_vien_dich_vu.LayDanhSachAsync());
        if (IsDisposed || man_hinh.ShowDialog(this) != DialogResult.OK) return;
        NhanVien? da_chon = ManHinhChonNhanVien.LayLuaChon();
        if (da_chon is null) return;
        _nhan_vien_ma = da_chon.Ma;
        _nhan_vien_ten.Text = $"{da_chon.Ma} - {da_chon.HoTen}";
    }

    private async Task LuuAsync()
    {
        if (_dang_xu_ly || _hien_tai_thao_tac == ChamCongThaoTac.TimKiem || _da_chon_trang_thai_ma.Length == 0) return;
        if (_hien_tai_thao_tac != ChamCongThaoTac.Them && _dang_sua_ban_ghi_ma.Length == 0) return;
        if (_hien_tai_thao_tac == ChamCongThaoTac.Xoa && MessageBox.Show(this, $"Xóa chấm công {_dang_sua_ban_ghi_ma}?",
            "Xác nhận xóa", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        await ThucHienAsync(async () =>
        {
            bool dang_them = _hien_tai_thao_tac == ChamCongThaoTac.Them, dang_xoa = _hien_tai_thao_tac == ChamCongThaoTac.Xoa;
            string da_luu_ma = _dang_sua_ban_ghi_ma;
            if (dang_xoa) await _cham_cong_dich_vu.XoaAsync(da_luu_ma);
            else da_luu_ma = await _cham_cong_dich_vu.LuuAsync(new ChamCong
            {
                Ma = dang_them ? "" : _dang_sua_ban_ghi_ma,
                MaNhanVien = _nhan_vien_ma,
                MaTrangThaiChamCong = _da_chon_trang_thai_ma,
                NgayLamViec = _lam_viec_ngay.Value.Date,
                GioVao = _kiem_tra_trong.Value.TimeOfDay,
                GioRa = _kiem_tra_ra.Value.TimeOfDay
            });
            _dang_sua_ban_ghi_ma = dang_xoa ? "" : da_luu_ma;
            try { await TaiLaiCotLoiAsync(); }
            catch
            {
                if (dang_them) { _hien_tai_thao_tac = ChamCongThaoTac.Sua; _dang_sua_ban_ghi_ma = da_luu_ma; _ma_o_nhap.Text = da_luu_ma; }
                throw;
            }
            _thong_bao_nhan.Text = dang_xoa ? $"Đã xóa chấm công {da_luu_ma}." : $"Đã lưu chấm công {da_luu_ma}.";
        });
    }

    private void ApDungNangCaoLoc()
    {
        if (_dang_xu_ly || _da_chon_trang_thai_ma.Length == 0) return;
        try
        {
            var loc = new BoLocChamCong
            {
                Ma = _loc_ma.Text,
                NhanVien = HoTroLocGiaoDien.GiaTri(_loc_nhan_vien),
                LamViecTu = _loc_tu.Checked ? _loc_tu.Value.Date : null,
                LamViecDen = _loc_den.Checked ? _loc_den.Value.Date : null,
                KhopBatKy = _nang_cao_tim_kiem.KhopBatKy,
                LoaiTruKetQuaKhop = _nang_cao_tim_kiem.LoaiTruKetQuaKhop
            };
            _ = _cham_cong_dich_vu.TimKiemTheoBoLoc(_cac_ban_ghi, _da_chon_trang_thai_ma, loc);
            _da_ap_dung_loc = loc;
            _ban_ghi_tim_kiem.Clear();
            KetXuatCacBanGhi();
        }
        catch (ArgumentException ex) { MessageBox.Show(this, ex.Message, "Kiểm tra bộ lọc", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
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
            if (!IsDisposed) MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK,
                ex is ArgumentException or InvalidOperationException ? MessageBoxIcon.Warning : MessageBoxIcon.Error);
        }
        finally
        {
            _dang_xu_ly = false;
            if (!IsDisposed) { UseWaitCursor = false; SuaCheDoHienThi(); }
        }
    }

    private static Button TaoNut(string van_ban) => new() { Text = van_ban, AutoSize = true, MinimumSize = new Size(80, 30), Margin = new Padding(3) };
    private static ListView TaoDanhSach() => new() { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, MultiSelect = false, HideSelection = false, GridLines = true };
    private static DateTimePicker NgayONhap(bool tuy_chon) => new() { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", ShowCheckBox = tuy_chon };
    private static DateTimePicker GioONhap() => new() { Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm:ss", ShowUpDown = true };
    private static void ThemTruong(TableLayoutPanel khung, string nhan, Control du_lieu_nhap, int cot, int dong)
    {
        khung.Controls.Add(new Label { Text = nhan, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, cot, dong);
        du_lieu_nhap.Dock = DockStyle.Fill;
        du_lieu_nhap.Margin = new Padding(3, 4, 8, 3);
        khung.Controls.Add(du_lieu_nhap, cot + 1, dong);
    }
    private enum ChamCongThaoTac { Them, Sua, Xoa, TimKiem }
}
