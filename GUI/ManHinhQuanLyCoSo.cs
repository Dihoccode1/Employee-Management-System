using DAO;

namespace GUI;

// Phần giao diện dùng chung: các màn hình con chỉ khai báo ô nhập và gọi BUS.
public abstract class ManHinhQuanLyCoSo : Form
{
    protected readonly DataGridView Bang = new();
    protected readonly TextBox TimKiemONhap = new();
    protected readonly Panel BoSungThanhCongCuKhung = new() { Dock = DockStyle.Fill, Visible = false };
    protected string DaChonMa = string.Empty;
    private readonly TableLayoutPanel _nhap_lieu = new();
    private readonly TableLayoutPanel _bo_cuc = new() { Dock = DockStyle.Fill, RowCount = 5, ColumnCount = 1 };
    private readonly FlowLayoutPanel _thanh_cong_cu = new();
    private readonly Label _ban_ghi_nhan = new();
    private readonly Label _thong_bao_nhan = new();
    private bool _la_dang_tai;
    private readonly string _co_so_du_lieu_kich_ban;

    protected ManHinhQuanLyCoSo(string tieu_de, string co_so_du_lieu_kich_ban = "03_QuanLyDuAn.sql")
    {
        _co_so_du_lieu_kich_ban = co_so_du_lieu_kich_ban;
        Text = tieu_de;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1180, 760);
        MinimumSize = new Size(960, 640);
        AutoScaleMode = AutoScaleMode.Font;
        Font = new Font("Segoe UI", 10);

        _bo_cuc.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        _bo_cuc.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
        _bo_cuc.RowStyles.Add(new RowStyle(SizeType.Absolute, 300));
        _bo_cuc.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _bo_cuc.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        _thanh_cong_cu.Dock = DockStyle.Fill;
        _thanh_cong_cu.Padding = new Padding(8);
        _thanh_cong_cu.WrapContents = false;
        TimKiemONhap.Width = 240;
        TimKiemONhap.PlaceholderText = "Tìm mã, tên, trạng thái...";
        TimKiemONhap.TextChanged += (_, _) =>
        {
            if (!_la_dang_tai)
            {
                ApDungTimKiem();
                BatDauMoiBanGhi();
                _thong_bao_nhan.Text = $"Đang hiển thị {Bang.Rows.Count} bản ghi.";
            }
        };
        _thanh_cong_cu.Controls.Add(TimKiemONhap);
        ThemNut("Tải lại", async () => await TaiLaiAsync());
        ThemNut("Thêm mới", () => { BatDauMoiBanGhi(); return Task.CompletedTask; });
        ThemNut("Lưu", async () =>
        {
            string id = await LuuBanGhiAsync();
            // Nếu tải lại bị lỗi, lần lưu sau vẫn cập nhật đúng bản ghi vừa tạo.
            DaChonMa = id;
            await TaiLaiAsync();
            _thong_bao_nhan.Text = $"Đã lưu bản ghi mã {id}.";
        });
        ThemNut("Xóa", async () =>
        {
            if (string.IsNullOrWhiteSpace(DaChonMa))
                throw new ArgumentException("Vui lòng chọn bản ghi cần xóa.");
            if (MessageBox.Show(this, "Xóa bản ghi đang chọn?", "Xác nhận xóa",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            await XoaBanGhiAsync();
            await TaiLaiAsync();
            _thong_bao_nhan.Text = "Đã xóa bản ghi.";
        });
        _ban_ghi_nhan.AutoSize = true;
        _ban_ghi_nhan.Margin = new Padding(12, 5, 0, 0);
        _thanh_cong_cu.Controls.Add(_ban_ghi_nhan);

        _nhap_lieu.Dock = DockStyle.Fill;
        _nhap_lieu.AutoScroll = true;
        _nhap_lieu.ColumnCount = 4;
        _nhap_lieu.Padding = new Padding(8);
        _nhap_lieu.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        _nhap_lieu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _nhap_lieu.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        _nhap_lieu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        Bang.Dock = DockStyle.Fill;
        Bang.ReadOnly = true;
        Bang.AllowUserToAddRows = false;
        Bang.AllowUserToDeleteRows = false;
        Bang.MultiSelect = false;
        Bang.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        Bang.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        Bang.AutoGenerateColumns = false;
        Bang.RowHeadersVisible = false;
        Bang.BackgroundColor = SystemColors.Window;
        Bang.SelectionChanged += (_, _) =>
        {
            if (_la_dang_tai) return;
            if (Bang.CurrentRow?.DataBoundItem == null) return;
            DienCacDuLieuNhap();
            _ban_ghi_nhan.Text = $"Đang sửa mã {DaChonMa}";
        };
        _thong_bao_nhan.Dock = DockStyle.Fill;
        _thong_bao_nhan.Padding = new Padding(8, 4, 0, 0);
        _bo_cuc.Controls.Add(_thanh_cong_cu, 0, 0);
        _bo_cuc.Controls.Add(BoSungThanhCongCuKhung, 0, 1);
        _bo_cuc.Controls.Add(_nhap_lieu, 0, 2);
        _bo_cuc.Controls.Add(Bang, 0, 3);
        _bo_cuc.Controls.Add(_thong_bao_nhan, 0, 4);
        Controls.Add(_bo_cuc);
        Shown += async (_, _) => await ThucHienAsync(TaiLaiAsync);
        BoCucCotBang.ApDung(this);
    }

    protected void DatBoSungThanhCongCuChieuCao(int chieu_cao)
    {
        BoSungThanhCongCuKhung.Visible = chieu_cao > 0;
        _bo_cuc.RowStyles[1] = new RowStyle(SizeType.Absolute, Math.Max(0, chieu_cao));
    }

    protected void DatTrangThaiThongBao(string thong_bao) => _thong_bao_nhan.Text = thong_bao;

    protected void ThemNut(string van_ban, Func<Task> thao_tac)
    {
        var nut = new Button { Text = van_ban, AutoSize = true };
        nut.Click += async (_, _) => await ThucHienAsync(thao_tac);
        _thanh_cong_cu.Controls.Add(nut);
    }

    private async Task ThucHienAsync(Func<Task> thao_tac)
    {
        _thanh_cong_cu.Enabled = false;
        _nhap_lieu.Enabled = false;
        Bang.Enabled = false;
        UseWaitCursor = true;
        try
        {
            await thao_tac();
        }
        catch (Exception ngoai_le) when (ngoai_le is ArgumentException or InvalidOperationException)
        {
            MessageBox.Show(this, ngoai_le.Message, "Kiểm tra dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception)
        {
            MessageBox.Show(this, $"Không thể truy cập dữ liệu. Kiểm tra SQL Server, biến HRM_CONNECTION_STRING và script {_co_so_du_lieu_kich_ban}.",
                "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _thanh_cong_cu.Enabled = true;
            _nhap_lieu.Enabled = true;
            Bang.Enabled = true;
            UseWaitCursor = false;
        }
    }

    private async Task TaiLaiAsync()
    {
        _la_dang_tai = true;
        try
        {
            await TaiCacBanGhiAsync();
            ApDungTimKiem();
            BatDauMoiBanGhi();
            _thong_bao_nhan.Text = $"Đang hiển thị {Bang.Rows.Count} bản ghi.";
        }
        finally
        {
            _la_dang_tai = false;
        }
    }

    protected void BatDauMoiBanGhi()
    {
        DaChonMa = string.Empty;
        Bang.ClearSelection();
        Bang.CurrentCell = null;
        XoaTrangCacDuLieuNhap();
        _ban_ghi_nhan.Text = "Đang thêm mới";
    }

    protected void ThemTruong(string nhan, Control du_lieu_nhap)
    {
        int chi_so = _nhap_lieu.Controls.Count / 2;
        int dong = chi_so / 2;
        int cot = (chi_so % 2) * 2;
        if (dong >= _nhap_lieu.RowCount)
        {
            _nhap_lieu.RowCount = dong + 1;
            _nhap_lieu.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        }
        _nhap_lieu.Controls.Add(new Label
        {
            Text = nhan,
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Left,
            Margin = new Padding(3, 10, 3, 0)
        }, cot, dong);
        du_lieu_nhap.Dock = DockStyle.Fill;
        du_lieu_nhap.Margin = new Padding(3, 6, 12, 6);
        _nhap_lieu.Controls.Add(du_lieu_nhap, cot + 1, dong);
    }

    /// <summary>Đặt ô nhập liệu kèm nút "..." ngay bên cạnh để mở form tra cứu.</summary>
    protected void ThemTruongVoiTraCuu(string nhan, Control du_lieu_nhap, EventHandler khi_tra_cuu_nhan_chuot)
    {
        var bo_chua = new TableLayoutPanel
        {
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        bo_chua.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bo_chua.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 36));
        bo_chua.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        du_lieu_nhap.Dock = DockStyle.Fill;
        du_lieu_nhap.Margin = Padding.Empty;
        var tra_cuu_nut = new Button
        {
            Text = "...",
            Dock = DockStyle.Fill,
            Margin = new Padding(4, 0, 0, 0)
        };
        tra_cuu_nut.Click += khi_tra_cuu_nhan_chuot;

        bo_chua.Controls.Add(du_lieu_nhap, 0, 0);
        bo_chua.Controls.Add(tra_cuu_nut, 1, 0);
        ThemTruong(nhan, bo_chua);
    }

    protected void ThemCot(string thuoc_tinh, string tieu_de, string? dinh_dang = null)
    {
        var cot = new DataGridViewTextBoxColumn { DataPropertyName = thuoc_tinh, HeaderText = tieu_de };
        if (dinh_dang != null) cot.DefaultCellStyle.Format = dinh_dang;
        Bang.Columns.Add(cot);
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

    protected static string LuaChonMa(ComboBox o_nhap) => o_nhap.SelectedValue is string id ? id : string.Empty;
    protected static DateTime? TuyChonNgay(DateTimePicker o_nhap) => o_nhap.Checked ? o_nhap.Value.Date : null;

    protected static void DatNgay(DateTimePicker o_nhap, DateTime? gia_tri)
    {
        o_nhap.Value = gia_tri ?? DateTime.Today;
        if (o_nhap.ShowCheckBox) o_nhap.Checked = gia_tri.HasValue;
    }

    protected abstract Task TaiCacBanGhiAsync();
    protected abstract void ApDungTimKiem();
    protected abstract void DienCacDuLieuNhap();
    protected abstract void XoaTrangCacDuLieuNhap();
    protected abstract Task<string> LuuBanGhiAsync();
    protected abstract Task XoaBanGhiAsync();
}
