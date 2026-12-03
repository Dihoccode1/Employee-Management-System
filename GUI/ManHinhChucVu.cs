using System.Collections;
using System.Globalization;
using BUS;
using DAO;

namespace GUI;

// GUI đổi chế độ và trình bày dữ liệu; kiểm tra nghiệp vụ ở BUS, SQL nằm trong DAO.
public sealed class ManHinhChucVu : Form
{
    private readonly ChucVuBUS _dich_vu;
    private ArrayList _da_luu_tam_cac_muc = new();
    private BoLocChucVu? _da_ap_dung_loc;
    private ChucVuThaoTac _hien_tai_thao_tac = ChucVuThaoTac.Them;
    private string _da_chon_ma = string.Empty;
    private string _tiep_theo_chuc_vu_ma = string.Empty;
    private bool _dang_cap_nhat_danh_sach;
    private bool _dang_xu_ly;

    private readonly Button _nut_them = TaoNut("Thêm");
    private readonly Button _nut_sua = TaoNut("Sửa");
    private readonly Button _nut_xoa = TaoNut("Xóa");
    private readonly Button _nut_tim_kiem = TaoNut("Tìm kiếm nâng cao");
    private readonly Button _nut_luu = TaoNut("Lưu chức vụ mới");
    private readonly Button _nut_moi = TaoNut("Làm mới");
    private readonly Button _nut_tai = TaoNut("Tải lại");
    private readonly Label _che_do_nhan = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.FromArgb(24, 90, 140), AutoEllipsis = true };
    private readonly Label _ban_ghi_nhan = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.DimGray };
    private readonly TextBox _o_chu_ma = new() { ReadOnly = true, TabStop = false, MaxLength = 25 };
    private readonly TextBox _o_chu_ten = new() { MaxLength = 100 };
    private readonly NumericUpDown _phu_cap = new() { DecimalPlaces = 2, ThousandsSeparator = true, Minimum = 0, Maximum = 9999999999999999.99m, Increment = 100000 };
    private readonly TextBox _o_chu_mo_ta = new() { MaxLength = 500, Multiline = true, ScrollBars = ScrollBars.Vertical };
    private readonly TextBox _nhanh_tim_kiem = new() { Dock = DockStyle.Fill, PlaceholderText = "Tìm theo mã, tên hoặc mô tả..." };
    private readonly TextBox _tim_kiem_ma = new() { MaxLength = 25, PlaceholderText = "Ví dụ: CV001" };
    private readonly TextBox _tim_kiem_ten = new() { MaxLength = 100, PlaceholderText = "Ví dụ: Nhân sự" };
    private readonly TextBox _tim_kiem_mo_ta = new() { MaxLength = 500, PlaceholderText = "Nhập nội dung cần tìm" };
    private readonly TextBox _tim_kiem_phu_cap_tu = new() { PlaceholderText = "Không giới hạn" };
    private readonly TextBox _tim_kiem_phu_cap_den = new() { PlaceholderText = "Không giới hạn" };
    private readonly ComboBox _tim_kiem_khop = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 245 };
    private readonly CheckBox _tim_kiem_loai_tru = new() { Text = "Loại trừ kết quả khớp", AutoSize = true, Margin = new Padding(8, 7, 12, 0) };
    private readonly Button _nut_ap_dung_tim_kiem = TaoNut("Tìm kiếm");
    private readonly Button _nut_xoa_trang_tim_kiem = TaoNut("Xóa bộ lọc");
    private readonly Label _tim_kiem_tong_hop = new() { Dock = DockStyle.Fill, ForeColor = Color.DimGray, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Text = "Chưa áp dụng bộ lọc." };
    private readonly Panel _noi_dung_khung = new() { Dock = DockStyle.Fill };
    private readonly TableLayoutPanel _nhap_lieu_khung = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4 };
    private readonly TableLayoutPanel _tim_kiem_khung = new() { Dock = DockStyle.Fill, Padding = new Padding(4), ColumnCount = 1, RowCount = 4 };
    private readonly TableLayoutPanel _nhanh_khung = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
    private readonly TableLayoutPanel _bo_cuc = new() { Dock = DockStyle.Fill, Padding = new Padding(8), ColumnCount = 1, RowCount = 7 };
    private readonly ListView _chuc_vu_danh_sach = new()
    {
        Dock = DockStyle.Fill,
        View = View.Details,
        FullRowSelect = true,
        MultiSelect = false,
        HideSelection = false,
        GridLines = true
    };

    public ManHinhChucVu(string? chuoi_ket_noi = null)
    {
        string ket_noi = chuoi_ket_noi ?? Environment.GetEnvironmentVariable("HRM_CONNECTION_STRING")
            ?? "Server=localhost;Database=HumanResourceManagement;Integrated Security=True;TrustServerCertificate=True";
        _dich_vu = BoTaoDichVu.TaoChucVuDichVu(ket_noi);
        Text = "Quản lý Chức vụ";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1000, 650);
        MinimumSize = new Size(720, 460);
        Font = new Font("Segoe UI", 9.5f);
        _tim_kiem_khop.Items.AddRange(["Khớp tất cả thông tin", "Khớp ít nhất một thông tin"]);
        _tim_kiem_khop.SelectedIndex = 0;
        _chuc_vu_danh_sach.Columns.Add("Mã chức vụ", 110);
        _chuc_vu_danh_sach.Columns.Add("Tên chức vụ", 210);
        _chuc_vu_danh_sach.Columns.Add("Phụ cấp chức vụ (đ)", 160, HorizontalAlignment.Right);
        _chuc_vu_danh_sach.Columns.Add("Mô tả", 285);
        TaoBoCuc();
        GanSuKienCacSuKien();
        ChuyenCheDo(ChucVuThaoTac.Them);
        Shown += async (_, _) => await ThucHienAsync(TaiLaiCotLoiAsync);
        BoCucCotBang.ApDung(this);
    }

    private void TaoBoCuc()
    {
        foreach (int chieu_cao in new[] { 42, 28, 184, 40, 34 })
            _bo_cuc.RowStyles.Add(new RowStyle(SizeType.Absolute, chieu_cao));
        _bo_cuc.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _bo_cuc.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        var thanh_cong_cu = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        thanh_cong_cu.Controls.AddRange([_nut_them, _nut_sua, _nut_xoa, _nut_tim_kiem]);
        _bo_cuc.Controls.Add(thanh_cong_cu, 0, 0);
        _bo_cuc.Controls.Add(_che_do_nhan, 0, 1);

        _nhap_lieu_khung.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        _nhap_lieu_khung.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _nhap_lieu_khung.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        _nhap_lieu_khung.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        _nhap_lieu_khung.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        _nhap_lieu_khung.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        ThemTruong(_nhap_lieu_khung, "Mã chức vụ:", _o_chu_ma, 0, 0);
        ThemTruong(_nhap_lieu_khung, "Tên chức vụ:", _o_chu_ten, 0, 1);
        ThemTruong(_nhap_lieu_khung, "Phụ cấp (đ):", _phu_cap, 0, 2);
        ThemTruong(_nhap_lieu_khung, "Mô tả:", _o_chu_mo_ta, 0, 3);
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
        _bo_cuc.Controls.Add(_chuc_vu_danh_sach, 0, 5);
        _bo_cuc.Controls.Add(_ban_ghi_nhan, 0, 6);
        Controls.Add(_bo_cuc);
    }

    private void TaoTimKiemKhung()
    {
        var khung=new KhungTimKiemNangCao(khop:_tim_kiem_khop,loai_tru:_tim_kiem_loai_tru,nut_tim:_nut_ap_dung_tim_kiem,nut_xoa:_nut_xoa_trang_tim_kiem);
        _tim_kiem_ma.PlaceholderText="VD: CV001";_tim_kiem_ten.PlaceholderText="VD: Trưởng phòng";_tim_kiem_mo_ta.PlaceholderText="VD: quản lý";
        _tim_kiem_phu_cap_tu.PlaceholderText="Từ; VD: 500.000";_tim_kiem_phu_cap_den.PlaceholderText="Đến; VD: 2.000.000";
        khung.ThemTruong("Mã chức vụ:",_tim_kiem_ma);khung.ThemTruong("Tên chức vụ:",_tim_kiem_ten);
        khung.ThemTruong("Phụ cấp từ/đến:",KhungTimKiemNangCao.TaoKhoang(_tim_kiem_phu_cap_tu,_tim_kiem_phu_cap_den));khung.ThemTruong("Mô tả:",_tim_kiem_mo_ta);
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
            ChuyenCheDo(ChucVuThaoTac.Them);
            await ThucHienAsync(LamMoiTiepTheoMaCotLoiAsync);
        };
        _nut_sua.Click += (_, _) => ChuyenCheDo(ChucVuThaoTac.Sua);
        _nut_xoa.Click += (_, _) => ChuyenCheDo(ChucVuThaoTac.Xoa);
        _nut_tim_kiem.Click += (_, _) => ChuyenCheDo(ChucVuThaoTac.TimKiem);
        _nut_luu.Click += async (_, _) => await LuuAsync();
        _nut_tai.Click += async (_, _) => await ThucHienAsync(TaiLaiCotLoiAsync);
        _nut_moi.Click += async (_, _) =>
        {
            if (_dang_xu_ly) return;
            DatLaiNhapLieu();
            if (_hien_tai_thao_tac == ChucVuThaoTac.Them) await ThucHienAsync(LamMoiTiepTheoMaCotLoiAsync);
        };
        _nut_ap_dung_tim_kiem.Click += (_, _) => ApDungTimKiem();
        _nut_xoa_trang_tim_kiem.Click += (_, _) => XoaTrangTimKiem();
        _nhanh_tim_kiem.TextChanged += (_, _) => KetXuatDanhSach(LocDaLuuTamCacMuc());
        _chuc_vu_danh_sach.SelectedIndexChanged += (_, _) =>
        {
            if (!_dang_cap_nhat_danh_sach && !_dang_xu_ly) ChonTuDanhSach();
        };
        foreach (TextBox du_lieu_nhap in new[] { _tim_kiem_ma, _tim_kiem_ten, _tim_kiem_mo_ta, _tim_kiem_phu_cap_tu, _tim_kiem_phu_cap_den })
            du_lieu_nhap.KeyDown += (_, tham_so) =>
            {
                if (tham_so.KeyCode != Keys.Enter || tham_so.SuppressKeyPress) return;
                tham_so.SuppressKeyPress = true;
                ApDungTimKiem();
            };
    }

    private void ChuyenCheDo(ChucVuThaoTac thao_tac)
    {
        if (_dang_xu_ly) return;
        _hien_tai_thao_tac = thao_tac;
        DatLaiNhapLieu(xoa_trang_lua_chon: thao_tac is ChucVuThaoTac.Them or ChucVuThaoTac.TimKiem);
        if (thao_tac is ChucVuThaoTac.Sua or ChucVuThaoTac.Xoa) ChonTuDanhSach();
        SuaCheDoHienThi();
    }

    private void SuaCheDoHienThi()
    {
        bool co_lua_chon = _da_chon_ma.Length > 0;
        bool che_do_tim = _hien_tai_thao_tac == ChucVuThaoTac.TimKiem;
        bool xoa_che_do = _hien_tai_thao_tac == ChucVuThaoTac.Xoa;
        _nhap_lieu_khung.Visible = !che_do_tim;
        _tim_kiem_khung.Visible = che_do_tim;
        if (che_do_tim) _tim_kiem_khung.BringToFront(); else _nhap_lieu_khung.BringToFront();
        _nhap_lieu_khung.Enabled = !_dang_xu_ly && (_hien_tai_thao_tac == ChucVuThaoTac.Them || co_lua_chon);
        _o_chu_ten.ReadOnly = _o_chu_mo_ta.ReadOnly = xoa_che_do;
        _phu_cap.ReadOnly = xoa_che_do;
        _phu_cap.Enabled = !xoa_che_do;
        _bo_cuc.RowStyles[2].Height = che_do_tim ? 220 : 184;
        _bo_cuc.RowStyles[4].Height = che_do_tim ? 0 : 34;
        _nhanh_khung.Visible = !che_do_tim;
        _nut_moi.Visible = _nut_luu.Visible = !che_do_tim;
        _nut_moi.Enabled = _nut_tai.Enabled = _chuc_vu_danh_sach.Enabled = !_dang_xu_ly;
        _nut_luu.Enabled = !_dang_xu_ly && (_hien_tai_thao_tac == ChucVuThaoTac.Them || co_lua_chon);
        _nut_luu.Text = _hien_tai_thao_tac switch { ChucVuThaoTac.Sua => "Lưu thay đổi", ChucVuThaoTac.Xoa => "Xác nhận xóa", _ => "Lưu chức vụ mới" };
        _che_do_nhan.Text = _hien_tai_thao_tac switch
        {
            ChucVuThaoTac.Sua => co_lua_chon ? $"Sửa chức vụ [{_da_chon_ma}]" : "Sửa: chọn chức vụ trong bảng bên dưới",
            ChucVuThaoTac.Xoa => co_lua_chon ? $"Xóa chức vụ [{_da_chon_ma}]" : "Xóa: chọn chức vụ trong bảng bên dưới",
            ChucVuThaoTac.TimKiem => "Tìm kiếm chức vụ",
            _ => "Thêm chức vụ mới"
        };
        Button dang_hoat_dong_nut = _hien_tai_thao_tac switch { ChucVuThaoTac.Sua => _nut_sua, ChucVuThaoTac.Xoa => _nut_xoa, ChucVuThaoTac.TimKiem => _nut_tim_kiem, _ => _nut_them };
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
            _o_chu_ma.Text = _hien_tai_thao_tac == ChucVuThaoTac.Them ? _tiep_theo_chuc_vu_ma : string.Empty;
            _o_chu_ten.Clear();
            _phu_cap.Value = 0;
            _o_chu_mo_ta.Clear();
            if (xoa_trang_lua_chon) _chuc_vu_danh_sach.SelectedItems.Clear();
        }
        finally { _dang_cap_nhat_danh_sach = false; }
        SuaCheDoHienThi();
    }

    private void ChonTuDanhSach()
    {
        if (_hien_tai_thao_tac is not (ChucVuThaoTac.Sua or ChucVuThaoTac.Xoa)) return;
        if (_chuc_vu_danh_sach.SelectedItems.Count != 1 || _chuc_vu_danh_sach.SelectedItems[0].Tag is not ChucVu muc)
        {
            DatLaiNhapLieu(xoa_trang_lua_chon: false);
            return;
        }
        _da_chon_ma = muc.Ma;
        _o_chu_ma.Text = muc.Ma;
        _o_chu_ten.Text = muc.Ten;
        _phu_cap.Value = muc.SoTienPhuCap;
        _o_chu_mo_ta.Text = muc.MoTa;
        SuaCheDoHienThi();
    }

    private async Task TaiLaiCotLoiAsync()
    {
        var cac_muc = await _dich_vu.LayDanhSachAsync();
        if (IsDisposed) return;
        _da_luu_tam_cac_muc = new ArrayList(cac_muc);
        KetXuatDanhSach(LocDaLuuTamCacMuc());
        if (_hien_tai_thao_tac == ChucVuThaoTac.Them) await LamMoiTiepTheoMaCotLoiAsync();
    }

    private async Task LamMoiTiepTheoMaCotLoiAsync()
    {
        string ma_tiep_theo = await _dich_vu.XemMaTiepTheoAsync();
        if (IsDisposed) return;
        _tiep_theo_chuc_vu_ma = ma_tiep_theo;
        if (_hien_tai_thao_tac == ChucVuThaoTac.Them) _o_chu_ma.Text = ma_tiep_theo;
    }

    private async Task LuuAsync()
    {
        if (_dang_xu_ly || _hien_tai_thao_tac == ChucVuThaoTac.TimKiem) return;
        if (_hien_tai_thao_tac != ChucVuThaoTac.Them && _da_chon_ma.Length == 0)
        {
            MessageBox.Show(this, "Chọn một chức vụ trong bảng bên dưới.", "Chọn chức vụ", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (_hien_tai_thao_tac == ChucVuThaoTac.Xoa && MessageBox.Show(this, $"Xóa chức vụ {_da_chon_ma} - {_o_chu_ten.Text}?", "Xác nhận xóa", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        await ThucHienAsync(async () =>
        {
            bool xoa_che_do = _hien_tai_thao_tac == ChucVuThaoTac.Xoa;
            string da_luu_ma = _da_chon_ma;
            if (xoa_che_do) await _dich_vu.XoaAsync(_da_chon_ma);
            else da_luu_ma = await _dich_vu.LuuAsync(new ChucVu
            {
                Ma = _hien_tai_thao_tac == ChucVuThaoTac.Them ? string.Empty : _da_chon_ma,
                Ten = _o_chu_ten.Text,
                MoTa = _o_chu_mo_ta.Text,
                SoTienPhuCap = _phu_cap.Value
            }, la_sua_che_do: _hien_tai_thao_tac == ChucVuThaoTac.Sua);
            await TaiLaiCotLoiAsync();
            if (!IsDisposed) MessageBox.Show(this, xoa_che_do ? $"Đã xóa chức vụ {da_luu_ma}." : $"Đã lưu chức vụ {da_luu_ma}.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
            if (!IsDisposed) MessageBox.Show(this, ex.Message, "Chức vụ", MessageBoxButtons.OK, ex is ArgumentException or InvalidOperationException ? MessageBoxIcon.Warning : MessageBoxIcon.Error);
        }
        finally
        {
            _dang_xu_ly = false;
            if (!IsDisposed) { UseWaitCursor = false; SuaCheDoHienThi(); }
        }
    }

    private ArrayList LocDaLuuTamCacMuc()
    {
        var nguon = _da_ap_dung_loc is null ? _da_luu_tam_cac_muc : _dich_vu.TimKiemTheoBoLoc(_da_luu_tam_cac_muc, _da_ap_dung_loc);
        return _dich_vu.TimKiem(nguon, _nhanh_tim_kiem.Text);
    }

    private void ApDungTimKiem()
    {
        try
        {
            var loc = new BoLocChucVu
            {
                Ma = _tim_kiem_ma.Text,
                Ten = _tim_kiem_ten.Text,
                MoTa = _tim_kiem_mo_ta.Text,
                PhuCapTu = DocPhuCap(_tim_kiem_phu_cap_tu, "Phụ cấp từ"),
                PhuCapDen = DocPhuCap(_tim_kiem_phu_cap_den, "Phụ cấp đến"),
                KhopBatKy = _tim_kiem_khop.SelectedIndex == 1,
                LoaiTruKetQuaKhop = _tim_kiem_loai_tru.Checked
            };
            var ket_qua = _dich_vu.TimKiemTheoBoLoc(_da_luu_tam_cac_muc, loc);
            _da_ap_dung_loc = loc;
            _nhanh_tim_kiem.Clear();
            KetXuatDanhSach(ket_qua);
            _tim_kiem_tong_hop.Text = $"Tìm thấy {ket_qua.Count} chức vụ.";
        }
        catch (ArgumentException ex) { MessageBox.Show(this, ex.Message, "Kiểm tra bộ lọc", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private void XoaTrangTimKiem()
    {
        _da_ap_dung_loc = null;
        _tim_kiem_ma.Clear();
        _tim_kiem_ten.Clear();
        _tim_kiem_mo_ta.Clear();
        _tim_kiem_phu_cap_tu.Clear();
        _tim_kiem_phu_cap_den.Clear();
        _tim_kiem_khop.SelectedIndex = 0;
        _tim_kiem_loai_tru.Checked = false;
        _nhanh_tim_kiem.Clear();
        KetXuatDanhSach(_da_luu_tam_cac_muc);
        _tim_kiem_tong_hop.Text = "Đã xóa bộ lọc, đang hiển thị toàn bộ chức vụ.";
    }

    private void KetXuatDanhSach(ArrayList nguon)
    {
        if (IsDisposed) return;
        _dang_cap_nhat_danh_sach = true;
        _chuc_vu_danh_sach.BeginUpdate();
        try
        {
            _chuc_vu_danh_sach.Items.Clear();
            foreach (object? doi_tuong in nguon)
                if (doi_tuong is ChucVu muc)
                    _chuc_vu_danh_sach.Items.Add(new ListViewItem([muc.Ma, muc.Ten, muc.SoTienPhuCap.ToString("N2"), muc.MoTa]) { Tag = muc });
        }
        finally { _chuc_vu_danh_sach.EndUpdate(); _dang_cap_nhat_danh_sach = false; }
        DatLaiNhapLieu();
        _ban_ghi_nhan.Text = $"Đang hiển thị {nguon.Count} / {_da_luu_tam_cac_muc.Count} chức vụ.";
    }

    private static decimal? DocPhuCap(TextBox du_lieu_nhap, string nhan)
    {
        return KhungTimKiemNangCao.DocSo(du_lieu_nhap,nhan);
    }

    private enum ChucVuThaoTac { Them, Sua, Xoa, TimKiem }
}
