using System.Data;
using System.Globalization;
using DAO;

namespace GUI;

internal sealed class HopThoaiGiaiThichKhoanLuong : Form
{
    public HopThoaiGiaiThichKhoanLuong(BangLuong bl, GiaiThichKhoanLuong chi_tiet)
    {
        Text = $"{chi_tiet.TieuDe} - {bl.Ma}";
        Name = "GiaiThichKhoanLuong";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1120, 610);
        MinimumSize = new Size(780, 480);
        MinimizeBox = false;
        ShowInTaskbar = false;
        Font = new Font("Segoe UI", 10f);
        BackColor = Color.White;

        var bo_cuc = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(16)
        };
        foreach (float cao in new[] { 38f, 30f, 66f })
            bo_cuc.RowStyles.Add(new RowStyle(SizeType.Absolute, cao));
        bo_cuc.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        bo_cuc.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
        bo_cuc.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        bo_cuc.Controls.Add(new Label
        {
            Text = chi_tiet.TieuDe, Dock = DockStyle.Fill, ForeColor = Color.FromArgb(44, 68, 92),
            Font = new Font(Font.FontFamily, 15f, FontStyle.Bold)
        }, 0, 0);
        bo_cuc.Controls.Add(new Label
        {
            Text = $"{bl.TenNhanVien}   |   Mã lương: {bl.Ma}   |   Kỳ: {bl.ThangLuong:00}/{bl.NamLuong}",
            Name = "ThongTinBanGhi", Dock = DockStyle.Fill
        }, 0, 1);
        bo_cuc.Controls.Add(new Label
        {
            Text = chi_tiet.DienGiai, Name = "DienGiai", Dock = DockStyle.Fill,
            Padding = new Padding(8), BackColor = Color.FromArgb(240, 245, 249)
        }, 0, 2);

        bo_cuc.Controls.Add(TaoBangChungTu(chi_tiet), 0, 3);

        bool khac = chi_tiet.TongNguon is decimal tong && tong != chi_tiet.SoDaLuu;
        bo_cuc.Controls.Add(new TextBox
        {
            Text = DoiChieu(chi_tiet),
            Name = "DoiChieuNguon", Dock = DockStyle.Fill, Margin = new Padding(8),
            ReadOnly = true, Multiline = true, BorderStyle = BorderStyle.None,
            ScrollBars = ScrollBars.Vertical, TabStop = false,
            ForeColor = khac || !chi_tiet.NguonDaLuu ? Color.FromArgb(139, 83, 0) : Color.FromArgb(17, 112, 81),
            BackColor = khac || !chi_tiet.NguonDaLuu ? Color.FromArgb(255, 248, 229) : Color.FromArgb(232, 246, 237)
        }, 0, 4);
        var dong_nut = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var dong_lai = new Button { Text = "Đóng", DialogResult = DialogResult.Cancel, AutoSize = true, MinimumSize = new Size(95, 32) };
        dong_nut.Controls.Add(dong_lai);
        bo_cuc.Controls.Add(dong_nut, 0, 5);
        AcceptButton = CancelButton = dong_lai;
        Controls.Add(bo_cuc);
    }

    // Dùng cùng bảng chứng từ trong pop-up từng ô và cửa sổ Xem chi tiết.
    internal static DataGridView TaoBangChungTu(GiaiThichKhoanLuong chi_tiet)
    {
        var du_lieu = new DataTable();
        foreach (string cot in chi_tiet.CacCot) du_lieu.Columns.Add(cot, typeof(object));
        foreach (var dong in chi_tiet.CacDong)
            du_lieu.Rows.Add(dong.Select(gia_tri => gia_tri ?? DBNull.Value).ToArray());
        var bang = new DataGridView
        {
            Name = "BangChungTuNguon", Dock = DockStyle.Fill, ReadOnly = true,
            AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false,
            AutoGenerateColumns = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
            ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { WrapMode = DataGridViewTriState.True, Padding = new Padding(4) },
            AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells, BackgroundColor = Color.White,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect, DataSource = du_lieu,
            DefaultCellStyle = new DataGridViewCellStyle { WrapMode = DataGridViewTriState.True, Padding = new Padding(4) },
            AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(246, 249, 251) }
        };
        bang.CellFormatting += (_, e) =>
        {
            if (e.Value is decimal so)
            {
                e.Value = so.ToString("N2", CultureInfo.GetCultureInfo("vi-VN"));
                e.CellStyle!.Alignment = DataGridViewContentAlignment.MiddleRight;
                e.FormattingApplied = true;
            }
            else if (e.Value is DateTime ngay)
            {
                e.Value = ngay.ToString("dd/MM/yyyy");
                e.FormattingApplied = true;
            }
        };
        void CanCot()
        {
            foreach (DataGridViewColumn cot in bang.Columns)
            {
                cot.MinimumWidth = cot.HeaderText.Contains("(đ)") ? 140
                    : cot.HeaderText.Contains("Lý do") || cot.HeaderText.Contains("Chi tiết") || cot.HeaderText.Contains("Cách tính") ? 180
                    : cot.HeaderText == "Dự án" ? 140 : cot.HeaderText.Contains("ngày", StringComparison.OrdinalIgnoreCase) ? 95 : 75;
                cot.FillWeight = cot.HeaderText.Contains("Lý do") || cot.HeaderText.Contains("Chi tiết")
                    || cot.HeaderText.Contains("Cách tính") ? 240 : cot.HeaderText == "Dự án" ? 180 : 100;
            }
        }
        bang.DataBindingComplete += (_, _) => CanCot();
        CanCot();
        return bang;
    }

    internal static string DoiChieu(GiaiThichKhoanLuong chi_tiet)
    {
        string so_luu = chi_tiet.SoDaLuu.ToString("N2", CultureInfo.GetCultureInfo("vi-VN"));
        string tong_nguon = chi_tiet.TongNguon is decimal t
            ? $"   Tổng chi tiết: {t.ToString("N2", CultureInfo.GetCultureInfo("vi-VN"))} {chi_tiet.DonVi}" : "";
        return $"Đã lưu trên bảng lương: {so_luu} {chi_tiet.DonVi}{tong_nguon}{Environment.NewLine}{chi_tiet.GhiChuNguon}"
            + (chi_tiet.CacDong.Count == 0 ? $"{Environment.NewLine}Không có chứng từ nguồn phù hợp trong kỳ." : "");
    }
}
