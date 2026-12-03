using DAO;

namespace GUI;

// GUI dùng chung cho bốn chế độ; BUS kiểm tra nghiệp vụ, DAO truy cập SQL.
public abstract class ManHinhThaoTacCoSo : Form
{
    protected readonly DataGridView _bang = new();
    protected readonly TextBox _tim_kiem_o_nhap = new();
    protected string _da_chon_ma = "";
    protected readonly KhungTimKiemNangCao _nang_cao_tim_kiem = new() { Visible = false };
    private readonly string _thuc_the_ten;
    private readonly TableLayoutPanel _bo_cuc = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7, Padding = new Padding(8) };
    private readonly TableLayoutPanel _nhap_lieu = new() { Dock = DockStyle.Fill, ColumnCount = 4, AutoScroll = true };
    private readonly Button _nut_them = TaoNut("Thêm");
    private readonly Button _nut_sua = TaoNut("Sửa");
    private readonly Button _nut_xoa = TaoNut("Xóa");
    private readonly Button _nut_tim_kiem = TaoNut("Tìm kiếm nâng cao");
    private readonly Button _nut_luu = TaoNut("Lưu");
    private readonly Button _nut_moi = TaoNut("Làm mới");
    private readonly Button _nut_tai_lai = TaoNut("Tải lại");
    private readonly TextBox _ma_o_nhap = new() { Dock = DockStyle.Fill, ReadOnly = true, TabStop = false };
    private readonly Label _ma_nhan = new() { Text = "Mã:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Label _che_do_nhan = new() { Dock = DockStyle.Fill, ForeColor = Color.FromArgb(24, 90, 140), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
    private readonly Label _thong_bao_nhan = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.DimGray };
    private BanGhiThaoTac _hien_tai_thao_tac = BanGhiThaoTac.Them;
    private string _tiep_theo_ma = "";
    private bool _dang_xu_ly, _lien_ket;
    private readonly Dictionary<TextBox, bool> _ban_dau_doc_chi = new();
    private readonly List<Button> _bo_sung_cac_thao_tac = new();

    protected ManHinhThaoTacCoSo(string tieu_de, string thuc_the_ten)
    {
        _thuc_the_ten = thuc_the_ten;
        Text = tieu_de;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1100, 740);
        MinimumSize = new Size(720, 460);
        Font = new Font("Segoe UI", 9.5f);
        foreach (int chieu_cao in new[] { 42, 34, 36, 84, 40 })
            _bo_cuc.RowStyles.Add(new RowStyle(SizeType.Absolute, chieu_cao));
        _bo_cuc.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _bo_cuc.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        var cac_che_do = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        cac_che_do.Controls.AddRange([_nut_them, _nut_sua, _nut_xoa, _nut_tim_kiem]);
        _bo_cuc.Controls.Add(cac_che_do, 0, 0);
        var che_do_thong_tin = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
        che_do_thong_tin.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        che_do_thong_tin.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42));
        che_do_thong_tin.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
        che_do_thong_tin.Controls.Add(_che_do_nhan, 0, 0);
        che_do_thong_tin.Controls.Add(_ma_nhan, 1, 0);
        che_do_thong_tin.Controls.Add(_ma_o_nhap, 2, 0);
        _bo_cuc.Controls.Add(che_do_thong_tin, 0, 1);
        var tim_kiem = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
        tim_kiem.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 85));
        tim_kiem.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tim_kiem.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        tim_kiem.Controls.Add(new Label { Text = "Tìm nhanh:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        _tim_kiem_o_nhap.Dock = DockStyle.Fill;
        _tim_kiem_o_nhap.PlaceholderText = "Tìm mã, tên, trạng thái...";
        tim_kiem.Controls.Add(_tim_kiem_o_nhap, 1, 0);
        tim_kiem.Controls.Add(_nut_tai_lai, 2, 0);
        _bo_cuc.Controls.Add(tim_kiem, 0, 2);
        _nhap_lieu.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        _nhap_lieu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _nhap_lieu.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        _nhap_lieu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        var noi_dung = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        noi_dung.Controls.Add(_nhap_lieu);
        noi_dung.Controls.Add(_nang_cao_tim_kiem);
        _bo_cuc.Controls.Add(noi_dung, 0, 3);
        var cac_thao_tac = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        cac_thao_tac.Controls.AddRange([_nut_luu, _nut_moi]);
        _bo_cuc.Controls.Add(cac_thao_tac, 0, 4);
        _bang.Dock = DockStyle.Fill;
        _bang.ReadOnly = true;
        _bang.AllowUserToAddRows = _bang.AllowUserToDeleteRows = false;
        _bang.MultiSelect = false;
        _bang.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _bang.AutoGenerateColumns = false;
        _bang.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _bang.RowHeadersVisible = false;
        _bang.BackgroundColor = SystemColors.Window;
        _bo_cuc.Controls.Add(_bang, 0, 5);
        _bo_cuc.Controls.Add(_thong_bao_nhan, 0, 6);
        Controls.Add(_bo_cuc);
        // Cửa sổ thấp vẫn chừa chỗ cho bảng; phần nhập liệu dài cuộn trong vùng riêng.
        _bo_cuc.ClientSizeChanged += (_, _) => CapNhatChieuCaoNhapLieu();
        _nang_cao_tim_kiem.AutoScroll = true;
        _nut_them.Click += async (_, _) =>
        {
            if (_dang_xu_ly) return;
            ChuyenCheDo(BanGhiThaoTac.Them);
            await ThucHienAsync(LamMoiTiepTheoMaCotLoiAsync);
        };
        _nut_sua.Click += (_, _) => ChuyenCheDo(BanGhiThaoTac.Sua);
        _nut_xoa.Click += (_, _) => ChuyenCheDo(BanGhiThaoTac.Xoa);
        _nut_tim_kiem.Click += (_, _) => ChuyenCheDo(BanGhiThaoTac.TimKiem);
        _nang_cao_tim_kiem.TimKiemDuocYeuCau += (_, _) => ApDungNangCaoLoc();
        _nang_cao_tim_kiem.XoaTrangDuocYeuCau += (_, _) =>
        {
            if (_dang_xu_ly) return;
            XoaTrangNangCaoLoc();
            _nang_cao_tim_kiem.XoaTrangCacDuLieuNhap();
            _tim_kiem_o_nhap.Clear();
            KetXuatCacBanGhi();
        };
        _nut_luu.Click += async (_, _) => await LuuAsync();
        _nut_tai_lai.Click += async (_, _) => await ThucHienAsync(TaiLaiCotLoiAsync);
        _nut_moi.Click += async (_, _) =>
        {
            if (_dang_xu_ly) return;
            DatLaiCacDuLieuNhap();
            if (_hien_tai_thao_tac == BanGhiThaoTac.Them) await ThucHienAsync(LamMoiTiepTheoMaCotLoiAsync);
        };
        _tim_kiem_o_nhap.TextChanged += (_, _) => { if (!_dang_xu_ly) KetXuatCacBanGhi(); };
        _bang.SelectionChanged += (_, _) => { if (!_dang_xu_ly && !_lien_ket) ChonBanGhi(); };
        Shown += async (_, _) => await ThucHienAsync(TaiLaiCotLoiAsync);
        FormClosing += (_, tham_so) => tham_so.Cancel = _dang_xu_ly;
        SuaCheDoHienThi();
        BoCucCotBang.ApDung(this);
    }

    private static Button TaoNut(string van_ban) => new()
    {
        Text = van_ban,
        AutoSize = true,
        MinimumSize = new Size(80, 30),
        Margin = new Padding(3)
    };

    private void ChuyenCheDo(BanGhiThaoTac thao_tac)
    {
        if (_dang_xu_ly) return;
        _hien_tai_thao_tac = thao_tac;
        DatLaiCacDuLieuNhap(xoa_trang_lua_chon: thao_tac is BanGhiThaoTac.Them or BanGhiThaoTac.TimKiem);
        if (thao_tac is BanGhiThaoTac.Sua or BanGhiThaoTac.Xoa) ChonBanGhi();
    }

    private void SuaCheDoHienThi()
    {
        bool co_lua_chon = _da_chon_ma.Length > 0;
        bool che_do_tim = _hien_tai_thao_tac == BanGhiThaoTac.TimKiem;
        _nhap_lieu.Visible = !che_do_tim;
        _nang_cao_tim_kiem.Visible = che_do_tim;
        _nang_cao_tim_kiem.Enabled = !_dang_xu_ly;
        if (che_do_tim) _nang_cao_tim_kiem.BringToFront(); else _nhap_lieu.BringToFront();
        _bo_cuc.RowStyles[4].Height = che_do_tim ? 0 : 40;
        CapNhatChieuCaoNhapLieu();
        _nut_moi.Visible = _nut_luu.Visible = !che_do_tim;
        _ma_o_nhap.Visible = !che_do_tim;
        _ma_nhan.Visible = !che_do_tim;
        bool co_the_sua = _hien_tai_thao_tac == BanGhiThaoTac.Them || co_lua_chon;
        _nhap_lieu.Enabled = !_dang_xu_ly && co_the_sua;
        DatNhapLieuDocChi(_nhap_lieu, _hien_tai_thao_tac == BanGhiThaoTac.Xoa);
        _nut_luu.Enabled = !_dang_xu_ly && co_the_sua;
        foreach (Button nut in _bo_sung_cac_thao_tac)
        {
            nut.Visible = !che_do_tim;
            nut.Enabled = !_dang_xu_ly && co_the_sua && _hien_tai_thao_tac != BanGhiThaoTac.Xoa;
        }
        _nut_luu.Text = _hien_tai_thao_tac switch
        {
            BanGhiThaoTac.Sua => "Lưu thay đổi",
            BanGhiThaoTac.Xoa => "Xác nhận xóa",
            _ => $"Lưu {_thuc_the_ten} mới"
        };
        _che_do_nhan.Text = _hien_tai_thao_tac switch
        {
            BanGhiThaoTac.Sua => co_lua_chon ? $"Sửa {_thuc_the_ten} [{_da_chon_ma}]" : $"Sửa: chọn {_thuc_the_ten} trong bảng bên dưới",
            BanGhiThaoTac.Xoa => co_lua_chon ? $"Xóa {_thuc_the_ten} [{_da_chon_ma}]" : $"Xóa: chọn {_thuc_the_ten} trong bảng bên dưới",
            BanGhiThaoTac.TimKiem => $"Tìm kiếm {_thuc_the_ten}",
            _ => $"Thêm {_thuc_the_ten} mới"
        };
        _nut_moi.Enabled = _nut_tai_lai.Enabled = _tim_kiem_o_nhap.Enabled = _bang.Enabled = !_dang_xu_ly;
        Button dang_hoat_dong = _hien_tai_thao_tac switch { BanGhiThaoTac.Sua => _nut_sua, BanGhiThaoTac.Xoa => _nut_xoa, BanGhiThaoTac.TimKiem => _nut_tim_kiem, _ => _nut_them };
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

    private void DatNhapLieuDocChi(Control bo_chua, bool doc_chi)
    {
        foreach (Control du_lieu_nhap in bo_chua.Controls)
        {
            switch (du_lieu_nhap)
            {
                case TextBox van_ban:
                    if (!_ban_dau_doc_chi.ContainsKey(van_ban)) _ban_dau_doc_chi[van_ban] = van_ban.ReadOnly;
                    van_ban.ReadOnly = doc_chi || _ban_dau_doc_chi[van_ban];
                    break;
                case NumericUpDown so: so.ReadOnly = doc_chi; so.Enabled = !doc_chi; break;
                case ComboBox or DateTimePicker or Button: du_lieu_nhap.Enabled = !doc_chi; break;
                default: DatNhapLieuDocChi(du_lieu_nhap, doc_chi); break;
            }
        }
    }

    private void CapNhatChieuCaoNhapLieu()
    {
        bool tim_kiem = _hien_tai_thao_tac == BanGhiThaoTac.TimKiem;
        int mong_muon = tim_kiem ? _nang_cao_tim_kiem.KhungChieuCao : _nhap_lieu.RowCount * 36 + 8;
        int hang_co_dinh = 42 + 34 + 36 + (tim_kiem ? 0 : 40) + 28 + _bo_cuc.Padding.Vertical;
        int kha_dung = Math.Max(80, _bo_cuc.ClientSize.Height - hang_co_dinh - 150);
        int chieu_cao = Math.Min(mong_muon, kha_dung);
        if (Math.Abs(_bo_cuc.RowStyles[3].Height - chieu_cao) >= 1)
            _bo_cuc.RowStyles[3].Height = chieu_cao;
    }

    private void DatLaiCacDuLieuNhap(bool xoa_trang_lua_chon = true)
    {
        _lien_ket = true;
        try
        {
            _da_chon_ma = "";
            if (xoa_trang_lua_chon) { _bang.ClearSelection(); _bang.CurrentCell = null; }
            XoaTrangCacDuLieuNhap();
            _ma_o_nhap.Text = _hien_tai_thao_tac == BanGhiThaoTac.Them ? _tiep_theo_ma : "";
        }
        finally { _lien_ket = false; }
        SuaCheDoHienThi();
    }

    private void ChonBanGhi()
    {
        if (_hien_tai_thao_tac is BanGhiThaoTac.Them or BanGhiThaoTac.TimKiem) return;
        if (_bang.SelectedRows.Count != 1 || _bang.CurrentRow?.DataBoundItem is null)
        {
            DatLaiCacDuLieuNhap(xoa_trang_lua_chon: false);
            return;
        }
        DienCacDuLieuNhap();
        _ma_o_nhap.Text = _da_chon_ma;
        SuaCheDoHienThi();
    }

    private void KetXuatCacBanGhi()
    {
        _lien_ket = true;
        try { ApDungTimKiem(); }
        finally { _lien_ket = false; }
        DatLaiCacDuLieuNhap();
        _thong_bao_nhan.Text = $"Đang hiển thị {_bang.Rows.Count} bản ghi.";
    }

    private async Task TaiLaiCotLoiAsync()
    {
        _lien_ket = true;
        try { await TaiCacBanGhiAsync(); }
        finally { _lien_ket = false; }
        if (IsDisposed) return;
        if (_hien_tai_thao_tac == BanGhiThaoTac.Them) await LamMoiTiepTheoMaCotLoiAsync();
        if (!IsDisposed) KetXuatCacBanGhi();
    }

    private async Task LamMoiTiepTheoMaCotLoiAsync()
    {
        string ma_tiep_theo = await XemMaTiepTheoAsync();
        if (IsDisposed) return;
        _tiep_theo_ma = ma_tiep_theo;
        if (_hien_tai_thao_tac == BanGhiThaoTac.Them) _ma_o_nhap.Text = ma_tiep_theo;
    }

    private async Task LuuAsync()
    {
        if (_hien_tai_thao_tac == BanGhiThaoTac.TimKiem) return;
        if (_dang_xu_ly || (_hien_tai_thao_tac != BanGhiThaoTac.Them && _da_chon_ma.Length == 0)) return;
        if (_hien_tai_thao_tac == BanGhiThaoTac.Xoa && MessageBox.Show(this,
            $"Xóa {_thuc_the_ten} {_da_chon_ma}?", "Xác nhận xóa", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        await ThucHienAsync(async () =>
        {
            bool dang_them = _hien_tai_thao_tac == BanGhiThaoTac.Them;
            bool dang_xoa = _hien_tai_thao_tac == BanGhiThaoTac.Xoa;
            string da_luu_ma = _da_chon_ma;
            if (dang_xoa) await XoaBanGhiAsync();
            else da_luu_ma = await LuuBanGhiAsync();
            // Ghi nhớ khóa đã lưu để không tạo trùng nếu tải lại gặp lỗi.
            _da_chon_ma = dang_xoa ? "" : da_luu_ma;
            try { await TaiLaiCotLoiAsync(); }
            catch
            {
                if (dang_them) { _hien_tai_thao_tac = BanGhiThaoTac.Sua; _da_chon_ma = da_luu_ma; _ma_o_nhap.Text = da_luu_ma; }
                throw;
            }
            _thong_bao_nhan.Text = dang_xoa ? $"Đã xóa {_thuc_the_ten} {da_luu_ma}." : $"Đã lưu {_thuc_the_ten} {da_luu_ma}.";
        });
    }

    protected async Task ThucHienAsync(Func<Task> thao_tac)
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

    // Thêm thao tác xem vào hàng nút phía trên, ngay trước nút tìm kiếm.
    protected Button ThemNutChucNang(string van_ban, Action thao_tac)
    {
        var nut = TaoNut(van_ban);
        nut.FlatStyle = FlatStyle.Flat;
        nut.FlatAppearance.BorderSize = 0;
        nut.BackColor = Color.FromArgb(44, 85, 119);
        nut.ForeColor = Color.White;
        nut.Click += (_, _) => { if (!_dang_xu_ly) thao_tac(); };
        Control hang_nut = _nut_tim_kiem.Parent!;
        hang_nut.Controls.Add(nut);
        hang_nut.Controls.SetChildIndex(nut, hang_nut.Controls.GetChildIndex(_nut_tim_kiem));
        return nut;
    }

    protected void ThemNut(string van_ban, Func<Task> thao_tac)
    {
        var nut = TaoNut(van_ban);
        nut.Click += async (_, _) =>
        {
            if (_hien_tai_thao_tac is BanGhiThaoTac.Them or BanGhiThaoTac.Sua) await ThucHienAsync(thao_tac);
        };
        _bo_sung_cac_thao_tac.Add(nut);
        _nut_luu.Parent!.Controls.Add(nut);
    }

    protected void ThemTruong(string nhan, Control du_lieu_nhap)
    {
        int chi_so = _nhap_lieu.Controls.Count / 2, dong = chi_so / 2, cot = (chi_so % 2) * 2;
        if (dong >= _nhap_lieu.RowCount)
        {
            _nhap_lieu.RowCount = dong + 1;
            _nhap_lieu.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            CapNhatChieuCaoNhapLieu();
        }
        _nhap_lieu.Controls.Add(new Label { Text = nhan, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, cot, dong);
        du_lieu_nhap.Dock = DockStyle.Fill;
        du_lieu_nhap.Margin = new Padding(3, 5, 8, 4);
        _nhap_lieu.Controls.Add(du_lieu_nhap, cot + 1, dong);
    }

    protected void ThemTruongVoiTraCuu(string nhan, Control du_lieu_nhap, EventHandler khi_tra_cuu_nhan_chuot)
    {
        var bo_chua = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        bo_chua.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bo_chua.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 36));
        du_lieu_nhap.Dock = DockStyle.Fill;
        du_lieu_nhap.Margin = Padding.Empty;
        var nut = new Button { Text = "…", Dock = DockStyle.Fill, Margin = new Padding(3, 0, 0, 0) };
        nut.Click += khi_tra_cuu_nhan_chuot;
        bo_chua.Controls.Add(du_lieu_nhap, 0, 0);
        bo_chua.Controls.Add(nut, 1, 0);
        ThemTruong(nhan, bo_chua);
    }

    protected void ThemCot(string thuoc_tinh, string tieu_de, string? dinh_dang = null)
    {
        var cot = new DataGridViewTextBoxColumn { DataPropertyName = thuoc_tinh, HeaderText = tieu_de };
        if (dinh_dang is not null) cot.DefaultCellStyle.Format = dinh_dang;
        _bang.Columns.Add(cot);
    }

    protected static ComboBox LuaChonONhap() => new() { DropDownStyle = ComboBoxStyle.DropDownList };
    protected static DateTimePicker NgayONhap(bool tuy_chon = false) => new()
    {
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "dd/MM/yyyy",
        ShowCheckBox = tuy_chon
    };
    protected static NumericUpDown SoONhap(decimal toi_da) => new()
    {
        Minimum = 0,
        Maximum = toi_da,
        DecimalPlaces = 2,
        ThousandsSeparator = true
    };
    protected static void LienKetCacLuaChon(ComboBox o_nhap, List<MucTraCuu> cac_lua_chon)
    {
        o_nhap.DisplayMember = nameof(MucTraCuu.Ten);
        o_nhap.ValueMember = nameof(MucTraCuu.Ma);
        o_nhap.DataSource = cac_lua_chon;
        o_nhap.SelectedIndex = -1;
    }
    protected static string LuaChonMa(ComboBox o_nhap) => o_nhap.SelectedValue as string ?? "";
    protected static DateTime? TuyChonNgay(DateTimePicker o_nhap) => o_nhap.Checked ? o_nhap.Value.Date : null;
    protected static void DatNgay(DateTimePicker o_nhap, DateTime? gia_tri)
    {
        o_nhap.Value = gia_tri ?? DateTime.Today;
        if (o_nhap.ShowCheckBox) o_nhap.Checked = gia_tri.HasValue;
    }

    private void ApDungNangCaoLoc()
    {
        if (_dang_xu_ly) return;
        try
        {
            DatNangCaoLoc();
            _tim_kiem_o_nhap.Clear();
            KetXuatCacBanGhi();
        }
        catch (ArgumentException ex) { MessageBox.Show(this, ex.Message, "Kiểm tra bộ lọc", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    protected static void LienKetTimKiemCacLuaChon(ComboBox o_nhap, List<MucTraCuu> cac_lua_chon)
    {
        string truoc_ma = LuaChonMa(o_nhap);
        LienKetCacLuaChon(o_nhap, [new MucTraCuu { Ma = "", Ten = "Tất cả" }, .. cac_lua_chon]);
        o_nhap.SelectedValue = truoc_ma;
    }

    protected abstract void DatNangCaoLoc();
    protected abstract void XoaTrangNangCaoLoc();
    protected abstract Task<string> XemMaTiepTheoAsync();
    protected abstract Task TaiCacBanGhiAsync();
    protected abstract void ApDungTimKiem();
    protected abstract void DienCacDuLieuNhap();
    protected abstract void XoaTrangCacDuLieuNhap();
    protected abstract Task<string> LuuBanGhiAsync();
    protected abstract Task XoaBanGhiAsync();
    private enum BanGhiThaoTac { Them, Sua, Xoa, TimKiem }
}
