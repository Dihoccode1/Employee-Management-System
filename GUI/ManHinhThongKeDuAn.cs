using BUS;
using DAO;

namespace GUI;

// GUI nhận bộ lọc và hiển thị kết quả từ BUS; không truy vấn SQL hoặc cộng tiền tại đây.
public sealed class ManHinhThongKeDuAn : Form
{
    private readonly ThongKeBUS _thong_ke_dich_vu;
    private readonly XuatBaoCaoDuAnPDFBUS _pdf_dich_vu;
    private readonly XuatThongKeDuAnExcelBUS _excel_dich_vu = BoTaoDichVu.TaoDuAnThongKeExcelDichVu();
    private CancellationTokenSource? _vong_doi = new();
    // Giữ token ngay khi tạo form; không truy cập Source.Token sau khi source đã Dispose.
    private readonly CancellationToken _huy_vong_doi;
    private BangThongKe? _hien_tai_bang_thong_ke;
    private bool _dang_tai;
    private readonly ComboBox _bao_cao_o_nhap = TaoOChon();
    private readonly Button _ngay_nut = TaoNut("Tính theo ngày");
    private readonly ComboBox _khoang_o_nhap = TaoOChon();
    private readonly ComboBox _nhom_o_nhap = TaoOChon();
    private readonly ComboBox _tron_chi_tieu_o_nhap = TaoOChon();
    private readonly NumericUpDown _nam_o_nhap = new() { Minimum = 1900, Maximum = 2200, Dock = DockStyle.Fill };
    private readonly DateTimePicker _tu_o_nhap = TaoNgay();
    private readonly DateTimePicker _den_o_nhap = TaoNgay();
    private readonly Panel _loc_khung = new() { Dock = DockStyle.Fill };
    private readonly DataGridView _bang = TaoBang();
    private readonly Label _ngan_sach_tong = TaoTong(Color.FromArgb(20, 110, 75));
    private readonly Label _phu_cap_tong = TaoTong(Color.FromArgb(35, 100, 175));
    private readonly Label _thuong_tong = TaoTong(Color.FromArgb(135, 65, 150));
    private readonly Label _trang_thai = new() { Dock = DockStyle.Fill, ForeColor = Color.DimGray, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
    private readonly BieuDoThongKe _cot_bieu_do = new(false);
    private readonly BieuDoThongKe _tron_bieu_do = new(true);
    private readonly Button _excel_nut = TaoNut("Xuất Excel");
    private readonly Button _pdf_nut = TaoNut("Xuất PDF");
    private readonly Button _cac_chi_tiet_nut = TaoNut("Chi tiết");

    public ManHinhThongKeDuAn(ThongKeBUS thong_ke_dich_vu, XuatBaoCaoDuAnPDFBUS pdf_dich_vu)
    {
        _huy_vong_doi = _vong_doi.Token;
        _thong_ke_dich_vu = thong_ke_dich_vu;
        _pdf_dich_vu = pdf_dich_vu;
        Text = "Thống kê tổng hợp";
        ClientSize = new Size(1180, 800);
        MinimumSize = new Size(760, 560);
        Font = new Font("Segoe UI", 9.5f);
        BackColor = Color.FromArgb(242, 245, 249);
        KhoiTaoCacBoLoc();
        TaoBoCuc();
        BoCucCotBang.ApDung(this);
        DatXuatDuocBat(false);
        Shown += async (_, _) => await TaiThongKeAsync();
        FormClosing += (_, _) => _vong_doi?.Cancel();
    }

    private void KhoiTaoCacBoLoc()
    {
        _bao_cao_o_nhap.DisplayMember = nameof(DinhNghiaBaoCaoThongKe.TieuDe);
        _bao_cao_o_nhap.ValueMember = nameof(DinhNghiaBaoCaoThongKe.Khoa);
        _bao_cao_o_nhap.DataSource = ThongKeBUS.CacBaoCao.ToList();
        SuaKhoangCacTuyChon();
        LienKetCacTuyChon(_nhom_o_nhap, [new("DEPARTMENT", "Phòng ban"), new("MANAGER", "Người quản lý")]);
        LienKetCacTuyChon(_tron_chi_tieu_o_nhap, [new("0", "Tỷ trọng ngân sách"), new("1", "Tỷ trọng phụ cấp"), new("2", "Tỷ trọng thưởng")]);
        _nam_o_nhap.Value = DateTime.Today.Year;
        DatLaiNgayKhoang();
        _nam_o_nhap.ValueChanged += (_, _) => DatLaiNgayKhoang();
        _tron_chi_tieu_o_nhap.SelectedIndexChanged += (_, _) => _tron_bieu_do.DatChiTieu(Math.Max(0, _tron_chi_tieu_o_nhap.SelectedIndex));
        _bao_cao_o_nhap.SelectedIndexChanged += async (_, _) =>
        {
            SuaKhoangCacTuyChon();
            if (IsHandleCreated && Visible) await TaiThongKeAsync();
        };
        _excel_nut.Click += (_, _) => XuatExcel();
        _pdf_nut.Click += (_, _) =>
        {
            if (_hien_tai_bang_thong_ke is null) return;
            if (_hien_tai_bang_thong_ke.DuAnTongHop is { } tong_hop)
            {
                using var xem_truoc = new HopThoaiXemBaoCaoDuAn(tong_hop, _pdf_dich_vu);
                xem_truoc.ShowDialog(this);
            }
            else
            {
                using var xem_truoc = new HopThoaiBaoCaoThongKe(_hien_tai_bang_thong_ke, _pdf_dich_vu);
                xem_truoc.ShowDialog(this);
            }
        };
        _cac_chi_tiet_nut.Click += (_, _) => HienThiCacChiTiet();
    }

    private void SuaKhoangCacTuyChon()
    {
        string da_chon = _khoang_o_nhap.SelectedValue?.ToString() ?? "QUARTER";
        string bao_cao_loai = _bao_cao_o_nhap.SelectedValue?.ToString() ?? "PROJECT";
        var dinh_nghia = ThongKeBUS.LayDinhNghia(bao_cao_loai);
        var cac_tuy_chon = new List<TuyChon> { new("QUARTER", "Theo quý"), new("MONTH", "Theo tháng"), new("YEAR", "Theo năm") };
        if (!dinh_nghia.HangThang) cac_tuy_chon.Add(new("DAY", "Theo ngày"));
        LienKetCacTuyChon(_khoang_o_nhap, cac_tuy_chon);
        _khoang_o_nhap.SelectedValue = dinh_nghia.HangThang && da_chon == "DAY" ? "MONTH" : da_chon;
        _khoang_o_nhap.Enabled = !dinh_nghia.TheoPhongBan;
        _ngay_nut.Enabled = !dinh_nghia.HangThang && !dinh_nghia.TheoPhongBan;
        _nhom_o_nhap.Enabled = bao_cao_loai == "PROJECT";
    }

    private void DatLaiNgayKhoang()
    {
        int nam = (int)_nam_o_nhap.Value;
        _tu_o_nhap.Value = new DateTime(nam, 1, 1);
        _den_o_nhap.Value = nam == DateTime.Today.Year ? DateTime.Today : new DateTime(nam, 12, 31);
    }

    private void TaoBoCuc()
    {
        var goc = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12, 8, 12, 4), ColumnCount = 1, RowCount = 4 };
        goc.RowStyles.Add(new RowStyle(SizeType.Absolute, 218));
        goc.RowStyles.Add(new RowStyle(SizeType.Absolute, 180));
        goc.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        goc.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        var cac_bo_loc = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 3, Padding = new Padding(4) };
        cac_bo_loc.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
        cac_bo_loc.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        cac_bo_loc.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        cac_bo_loc.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        cac_bo_loc.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        cac_bo_loc.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        cac_bo_loc.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        ThemLoc(cac_bo_loc, "Loại thống kê:", _bao_cao_o_nhap, 0, 0);
        var ky_cac_dieu_khien = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = Padding.Empty };
        ky_cac_dieu_khien.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ky_cac_dieu_khien.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 50));
        ky_cac_dieu_khien.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        ky_cac_dieu_khien.Controls.Add(_khoang_o_nhap, 0, 0);
        ky_cac_dieu_khien.Controls.Add(new Label { Text = "Năm:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 1, 0);
        ky_cac_dieu_khien.Controls.Add(_nam_o_nhap, 2, 0);
        ThemLoc(cac_bo_loc, "Kỳ:", ky_cac_dieu_khien, 2, 0);
        ThemLoc(cac_bo_loc, "Từ ngày:", _tu_o_nhap, 0, 1);
        ThemLoc(cac_bo_loc, "Đến ngày:", _den_o_nhap, 2, 1);
        var cac_thao_tac = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, Padding = new Padding(0, 2, 0, 0), Margin = Padding.Empty };
        var sua_nut = TaoNut("Cập nhật bảng");
        sua_nut.BackColor = Color.FromArgb(17, 126, 96);
        sua_nut.ForeColor = Color.White;
        sua_nut.FlatAppearance.BorderSize = 0;
        sua_nut.Click += async (_, _) => await TaiThongKeAsync();
        _ngay_nut.Click += async (_, _) => { _khoang_o_nhap.SelectedValue = "DAY"; await TaiThongKeAsync(); };
        cac_thao_tac.Controls.AddRange([sua_nut, _ngay_nut, _excel_nut, _pdf_nut, _cac_chi_tiet_nut]);
        cac_thao_tac.Controls.Add(new Label { Text = "Nhóm:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) });
        _nhom_o_nhap.Dock = DockStyle.None;
        _nhom_o_nhap.Width = 135;
        cac_thao_tac.Controls.Add(_nhom_o_nhap);
        cac_bo_loc.Controls.Add(cac_thao_tac, 0, 2);
        cac_bo_loc.SetColumnSpan(cac_thao_tac, 4);
        _loc_khung.Controls.Add(cac_bo_loc);
        var loc_goc = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        loc_goc.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        loc_goc.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
        loc_goc.Controls.Add(_loc_khung, 0, 0);
        var cac_tong = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Padding = new Padding(10, 0, 6, 0) };
        for (int chi_so = 0; chi_so < 3; chi_so++) cac_tong.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
        cac_tong.Controls.Add(_ngan_sach_tong, 0, 0);
        cac_tong.Controls.Add(_phu_cap_tong, 1, 0);
        cac_tong.Controls.Add(_thuong_tong, 2, 0);
        loc_goc.Controls.Add(cac_tong, 0, 1);
        goc.Controls.Add(NgatDong("Điều kiện lọc · Báo cáo tổng hợp", loc_goc), 0, 0);
        _bang.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(DongBangThongKe.Nhan), HeaderText = "Kỳ" });
        foreach (var (thuoc_tinh, tieu_de) in new[] { ("Dau", "Ngân sách (đ)"), ("ThuHai", "Phụ cấp (đ)"), ("ThuBa", "Thưởng (đ)") })
            _bang.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = thuoc_tinh,
                HeaderText = tieu_de,
                DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight }
            });
        goc.Controls.Add(NgatDong("Bảng thống kê", _bang), 0, 1);
        var cac_bieu_do = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        cac_bieu_do.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        cac_bieu_do.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        cac_bieu_do.Controls.Add(NgatDong("Biểu đồ cột", _cot_bieu_do), 0, 0);
        var tron_khung = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        tron_khung.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        tron_khung.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tron_khung.Controls.Add(_tron_chi_tieu_o_nhap, 0, 0);
        tron_khung.Controls.Add(_tron_bieu_do, 0, 1);
        cac_bieu_do.Controls.Add(NgatDong("Biểu đồ tròn", tron_khung), 1, 0);
        goc.Controls.Add(cac_bieu_do, 0, 2);
        goc.Controls.Add(_trang_thai, 0, 3);
        Controls.Add(goc);
    }

    private async Task TaiThongKeAsync()
    {
        if (_dang_tai || IsDisposed || Disposing || _huy_vong_doi.IsCancellationRequested) return;
        _dang_tai = true;
        _loc_khung.Enabled = false;
        _tron_chi_tieu_o_nhap.Enabled = false;
        DatXuatDuocBat(false);
        UseWaitCursor = true;
        _trang_thai.Text = "Đang đọc số liệu từ database…";
        try
        {
            var loc = new BoLocBangThongKeDuAn
            {
                Khoang = _khoang_o_nhap.SelectedValue?.ToString() ?? "QUARTER",
                Nam = (int)_nam_o_nhap.Value,
                TuNgay = _tu_o_nhap.Value.Date,
                DenNgay = _den_o_nhap.Value.Date,
                NganSachNhomTheo = _nhom_o_nhap.SelectedValue?.ToString() ?? "DEPARTMENT"
            };
            string bao_cao_loai = _bao_cao_o_nhap.SelectedValue?.ToString() ?? "PROJECT";
            var bang_thong_ke = await _thong_ke_dich_vu.LayBangThongKeAsync(bao_cao_loai, loc, _huy_vong_doi);
            if (IsDisposed || Disposing || _huy_vong_doi.IsCancellationRequested) return;
            _hien_tai_bang_thong_ke = bang_thong_ke;
            _bang.Columns[0].HeaderText = bang_thong_ke.NhomTieuDe;
            for (int chi_so = 0; chi_so < 3; chi_so++)
            {
                _bang.Columns[chi_so + 1].HeaderText = $"{bang_thong_ke.CacCot[chi_so]} ({bang_thong_ke.DonVi})";
                _bang.Columns[chi_so + 1].DefaultCellStyle.Format = bang_thong_ke.SoDinhDang;
            }
            _bang.DataSource = bang_thong_ke.CacDong;
            DatCacTong(_ngan_sach_tong, 0, bang_thong_ke);
            DatCacTong(_phu_cap_tong, 1, bang_thong_ke);
            DatCacTong(_thuong_tong, 2, bang_thong_ke);
            LienKetCacTuyChon(_tron_chi_tieu_o_nhap, bang_thong_ke.CacCot.Select((tieu_de, chi_so) => new TuyChon(chi_so.ToString(), $"Tỷ trọng {tieu_de.ToLower()}")).ToList());
            _cot_bieu_do.DatDuLieu(bang_thong_ke);
            _tron_bieu_do.DatDuLieu(bang_thong_ke);
            _trang_thai.Text = $"{bang_thong_ke.CacDong.Count:N0} nhóm · {bang_thong_ke.NguonSoLuong:N0} bản ghi · {bang_thong_ke.NgayCoSo}";
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            if (IsDisposed || Disposing || _huy_vong_doi.IsCancellationRequested) return;
            _trang_thai.Text = "Chưa cập nhật được số liệu. Bảng và tệp xuất vẫn dùng lần tải thành công gần nhất.";
            MessageBox.Show(this, ex.Message, "Thống kê tổng hợp", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            _dang_tai = false;
            if (!IsDisposed && !Disposing && !_huy_vong_doi.IsCancellationRequested)
            {
                UseWaitCursor = false;
                _loc_khung.Enabled = true;
                _tron_chi_tieu_o_nhap.Enabled = true;
                DatXuatDuocBat(_hien_tai_bang_thong_ke is not null);
            }
        }
    }

    private void XuatExcel()
    {
        if (_hien_tai_bang_thong_ke is null) return;
        using var hop_thoai = new SaveFileDialog { Filter = "Excel 97–2003 (*.xls)|*.xls", FileName = $"ThongKe_{_hien_tai_bang_thong_ke.BaoCaoLoai}_{_hien_tai_bang_thong_ke.TuNgay:yyyyMMdd}_{_hien_tai_bang_thong_ke.DenNgay:yyyyMMdd}.xls" };
        if (hop_thoai.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            _excel_dich_vu.XuatXLS(hop_thoai.FileName, _hien_tai_bang_thong_ke);
            MessageBox.Show(this, "Đã xuất bảng thống kê ra Excel.", "Xuất Excel", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Không thể xuất Excel", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    // Giữ ba bảng chi tiết: ngân sách theo nhóm, phụ cấp và thưởng theo dự án.
    private void HienThiCacChiTiet()
    {
        if (_hien_tai_bang_thong_ke is null) return;
        if (_hien_tai_bang_thong_ke.DuAnTongHop is not { } tong_hop)
        {
            using var bao_cao = new HopThoaiBaoCaoThongKe(_hien_tai_bang_thong_ke, _pdf_dich_vu);
            bao_cao.ShowDialog(this);
            return;
        }
        using var hop_thoai = new Form { Text = $"Chi tiết thống kê · {tong_hop.KyTieuDe}", Size = new Size(1050, 620), MinimumSize = new Size(700, 420), StartPosition = FormStartPosition.CenterParent, Font = Font };
        var cac_the = new TabControl { Dock = DockStyle.Fill };
        foreach (var (tieu_de, cac_dong, tong, tieu_chi) in new[]
        {
            ("Ngân sách", tong_hop.NganSachCacDong, tong_hop.TongNganSach, tong_hop.NganSachTieuChiTieuDe),
            ("Phụ cấp", tong_hop.PhuCapCacDong, tong_hop.TongPhuCap, "Dự án"),
            ("Thưởng", tong_hop.ThuongCacDong, tong_hop.TongThuong, "Dự án")
        })
        {
            var trang = new TabPage(tieu_de);
            var bang = TaoBang();
            bang.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "NhomTen", HeaderText = tieu_chi });
            bang.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "MucSoLuong", HeaderText = tieu_de == "Ngân sách" ? "Số dự án" : "Số chi tiết" });
            bang.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "SoTien", HeaderText = "Số tiền (đ)", DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight } });
            bang.DataSource = cac_dong;
            trang.Controls.Add(bang);
            trang.Controls.Add(new Label { Text = $"Tổng {tieu_de.ToLower()}: {tong:N0} đ", Dock = DockStyle.Bottom, Height = 32, Padding = new Padding(8), ForeColor = Color.FromArgb(17, 126, 96) });
            cac_the.TabPages.Add(trang);
        }
        hop_thoai.Controls.Add(cac_the);
        BoCucCotBang.ApDung(hop_thoai);
        hop_thoai.ShowDialog(this);
    }

    private void DatXuatDuocBat(bool duoc_bat) => _excel_nut.Enabled = _pdf_nut.Enabled = _cac_chi_tiet_nut.Enabled = duoc_bat;
    private static void DatCacTong(Label nhan, int chi_so, BangThongKe bang_thong_ke) =>
        nhan.Text = $"{bang_thong_ke.CacCot[chi_so]}\nNăm {bang_thong_ke.Nam}: {bang_thong_ke.NamCacTong[chi_so].ToString(bang_thong_ke.SoDinhDang)} {bang_thong_ke.DonVi}\n" +
            $"Kỳ lọc: {bang_thong_ke.KhoangCacTong[chi_so].ToString(bang_thong_ke.SoDinhDang)} {bang_thong_ke.DonVi}";
    private static void ThemLoc(TableLayoutPanel khung, string tieu_de, Control dieu_khien, int cot, int dong)
    {
        khung.Controls.Add(new Label { Text = tieu_de, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, cot, dong);
        khung.Controls.Add(dieu_khien, cot + 1, dong);
    }
    private static ComboBox TaoOChon() => new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
    private static DateTimePicker TaoNgay() => new() { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", MinDate = new DateTime(1900, 1, 1), MaxDate = new DateTime(2200, 12, 31) };
    private static Button TaoNut(string tieu_de) => new() { Text = tieu_de, AutoSize = true, Height = 32, MinimumSize = new Size(95, 32), FlatStyle = FlatStyle.Flat, BackColor = Color.White, Margin = new Padding(0, 0, 8, 0) };
    private static Label TaoTong(Color mau) => new() { Dock = DockStyle.Fill, ForeColor = mau, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
    private static GroupBox NgatDong(string tieu_de, Control con)
    {
        var nhom = new GroupBox { Text = tieu_de, Dock = DockStyle.Fill, Padding = new Padding(8), BackColor = Color.White, Margin = new Padding(0, 0, 6, 8) };
        nhom.Controls.Add(con);
        return nhom;
    }
    private static DataGridView TaoBang() => new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AutoGenerateColumns = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        BackgroundColor = Color.White,
        BorderStyle = BorderStyle.FixedSingle,
        RowHeadersWidth = 24,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false,
        EnableHeadersVisualStyles = false,
        ColumnHeadersHeight = 30,
        ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(232, 242, 247), ForeColor = Color.FromArgb(32, 58, 75) },
        AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(248, 250, 252) }
    };
    private static void LienKetCacTuyChon(ComboBox o_nhap, List<TuyChon> cac_tuy_chon)
    {
        o_nhap.DisplayMember = nameof(TuyChon.Nhan);
        o_nhap.ValueMember = nameof(TuyChon.GiaTri);
        o_nhap.DataSource = cac_tuy_chon;
    }
    private sealed record TuyChon(string GiaTri, string Nhan);
    protected override void Dispose(bool dang_giai_phong)
    {
        if (dang_giai_phong)
        {
            // Close và Dispose có thể được gọi liên tiếp; chỉ nhận quyền dọn source đúng một lần.
            var vong_doi = Interlocked.Exchange(ref _vong_doi, null);
            if (vong_doi is not null)
            {
                try { vong_doi.Cancel(); }
                finally { vong_doi.Dispose(); }
            }
        }
        base.Dispose(dang_giai_phong);
    }
}
