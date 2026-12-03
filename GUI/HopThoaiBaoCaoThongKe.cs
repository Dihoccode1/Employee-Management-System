using BUS;
using DAO;

namespace GUI;

// Xem đúng bảng đã nạp và xuất PDF với nhãn/đơn vị tương ứng.
internal sealed class HopThoaiBaoCaoThongKe : Form
{
    public HopThoaiBaoCaoThongKe(BangThongKe bang_thong_ke, XuatBaoCaoDuAnPDFBUS pdf_dich_vu)
    {
        Text = bang_thong_ke.TieuDe;
        Size = new Size(1000, 620);
        MinimumSize = new Size(720, 420);
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9.5f);
        var goc = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4, ColumnCount = 1, Padding = new Padding(10) };
        goc.RowStyles.Add(new RowStyle(SizeType.Absolute, 85));
        goc.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        goc.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));
        goc.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        goc.Controls.Add(new Label { Dock = DockStyle.Fill, Text = $"{bang_thong_ke.TieuDe}\nTừ {bang_thong_ke.TuNgay:dd/MM/yyyy} đến {bang_thong_ke.DenNgay:dd/MM/yyyy} · Đơn vị: {bang_thong_ke.DonVi}\n{bang_thong_ke.NgayCoSo}" }, 0, 0);
        var bang = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AutoGenerateColumns = false, BackgroundColor = Color.White };
        bang.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Nhan", HeaderText = bang_thong_ke.NhomTieuDe });
        string[] cac_thuoc_tinh = ["Dau", "ThuHai", "ThuBa"];
        for (int chi_so = 0; chi_so < 3; chi_so++)
            bang.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = cac_thuoc_tinh[chi_so],
                HeaderText = bang_thong_ke.CacCot[chi_so],
                DefaultCellStyle = new DataGridViewCellStyle { Format = bang_thong_ke.SoDinhDang, Alignment = DataGridViewContentAlignment.MiddleRight }
            });
        bang.DataSource = bang_thong_ke.CacDong;
        goc.Controls.Add(bang, 0, 1);
        goc.Controls.Add(new Label { Dock = DockStyle.Fill, Text = string.Join("\n", bang_thong_ke.CacCot.Select((cot, chi_so) => $"Tổng {cot.ToLower()}: {bang_thong_ke.KhoangCacTong[chi_so].ToString(bang_thong_ke.SoDinhDang)} {bang_thong_ke.DonVi}")) }, 0, 2);
        var luu_nut = new Button { Text = "Lưu PDF…", AutoSize = true, Anchor = AnchorStyles.Right };
        luu_nut.Click += (_, _) =>
        {
            using var hop_thoai = new SaveFileDialog { Filter = "PDF (*.pdf)|*.pdf", FileName = $"ThongKe_{bang_thong_ke.BaoCaoLoai}_{bang_thong_ke.TuNgay:yyyyMMdd}_{bang_thong_ke.DenNgay:yyyyMMdd}.pdf" };
            if (hop_thoai.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                pdf_dich_vu.XuatBangThongKeDenPdf(hop_thoai.FileName, bang_thong_ke);
                MessageBox.Show(this, "Đã xuất PDF.", "Báo cáo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Không thể xuất PDF", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        };
        goc.Controls.Add(luu_nut, 0, 3);
        Controls.Add(goc);
        BoCucCotBang.ApDung(this);
    }
}
