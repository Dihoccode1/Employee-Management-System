using System.Globalization;
using System.Text;
using BUS;
using DAO;

namespace GUI;

/// <summary>Hộp thoại xem trước tóm tắt báo cáo thống kê dự án và xuất ra tệp PDF [D7].</summary>
// Hiển thị nội dung xem trước và dùng XuatBaoCaoDuAnPDFBUS.cs để lưu báo cáo.
public sealed class HopThoaiXemBaoCaoDuAn : Form
{
    private readonly TongHopThongKeDuAn _tong_hop;
    private readonly XuatBaoCaoDuAnPDFBUS _pdf_dich_vu;

    // TƯ DUY: Nhận bản thống kê và dịch vụ xuất PDF để dựng cửa sổ xem trước.
    public HopThoaiXemBaoCaoDuAn(TongHopThongKeDuAn tong_hop, XuatBaoCaoDuAnPDFBUS pdf_dich_vu)
    {
        // Bước 1: Giữ bản thống kê để nội dung xem trước và tệp xuất dùng cùng dữ liệu.
        _tong_hop = tong_hop;
        _pdf_dich_vu = pdf_dich_vu;

        Text = "Xem trước và xuất báo cáo dự án ra PDF";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(780, 560);
        MinimumSize = new Size(640, 440);
        Font = new Font("Segoe UI", 9.5f);

        var xem_truoc_o_nhap = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Consolas", 10f),
            Text = TaoXemTruocVanBan(_tong_hop)
        };

        FlowLayoutPanel duoi_khung = TaoCacNut();

        Controls.Add(xem_truoc_o_nhap);
        Controls.Add(duoi_khung);
    }

    // TƯ DUY: Cho người dùng xem trước hoặc chọn nơi lưu báo cáo PDF.
    private void XuatPdf()
    {
        // Bước 1: Chỉ dùng dữ liệu thống kê hiện có và đường dẫn người dùng xác nhận.
        using var hop_thoai = new SaveFileDialog
        {
            Filter = "PDF Document (*.pdf)|*.pdf",
            FileName = $"BaoCaoThongKeDuAn_{DateTime.Now:yyyyMMdd_HHmm}.pdf"
        };
        if (hop_thoai.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            _pdf_dich_vu.XuatTongHopDenPdf(hop_thoai.FileName, _tong_hop);
            MessageBox.Show(this, $"Đã xuất báo cáo PDF thành công:\n{hop_thoai.FileName}", "Xuất PDF",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Lỗi xuất báo cáo PDF", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // TƯ DUY: Tạo phần nội dung văn bản cho cửa sổ xem trước.
    private static string TaoXemTruocVanBan(TongHopThongKeDuAn tong_hop)
    {
        // Bước 1: Hiển thị số liệu theo từng phần và giữ định dạng tiền.
        var sb = new StringBuilder();
        sb.AppendLine("BÁO CÁO THỐNG KÊ DỰ ÁN THEO KỲ");
        sb.AppendLine($"Kỳ lọc: {tong_hop.KyTieuDe}");
        sb.AppendLine($"Tiêu chí nhóm ngân sách: {tong_hop.NganSachTieuChiTieuDe}");
        sb.AppendLine($"Thời điểm lập: {tong_hop.TaoLucLuc:dd/MM/yyyy HH:mm}");
        sb.AppendLine(new string('=', 68));
        sb.AppendLine();

        NoiMuc(sb, $"1. NGÂN SÁCH DỰ ÁN (theo {tong_hop.NganSachTieuChiTieuDe})", tong_hop.NganSachCacDong, tong_hop.TongNganSach);
        NoiMuc(sb, "2. PHỤ CẤP DỰ ÁN (từ Chi tiết dự án)", tong_hop.PhuCapCacDong, tong_hop.TongPhuCap);
        NoiMuc(sb, "3. THƯỞNG DỰ ÁN (từ Chi tiết dự án)", tong_hop.ThuongCacDong, tong_hop.TongThuong);
        return sb.ToString();
    }

    // TƯ DUY: Tạo phần nội dung văn bản cho cửa sổ xem trước.
    private static void NoiMuc(StringBuilder sb, string tieu_de, IReadOnlyList<DongThongKeDuAn> cac_dong, decimal tong)
    {
        // Bước 1: Hiển thị số liệu theo từng phần và giữ định dạng tiền.
        sb.AppendLine(tieu_de);
        sb.AppendLine(new string('-', 68));
        if (cac_dong.Count == 0)
        {
            sb.AppendLine("  (Không có dữ liệu)");
        }
        else
        {
            foreach (DongThongKeDuAn dong in cac_dong)
                sb.AppendLine($"  - {dong.NhomTen,-36} | SL: {dong.MucSoLuong,3} | {dong.SoTien.ToString("N0", CultureInfo.InvariantCulture),15} VNĐ");
        }
        sb.AppendLine($"  => TỔNG CỘNG: {tong.ToString("N0", CultureInfo.InvariantCulture)} VNĐ");
        sb.AppendLine();
    }

    // TƯ DUY: Trả về hàng nút xem trước và lưu PDF.
    private FlowLayoutPanel TaoCacNut()
    {
        // Bước 1: Gắn nút đóng và nút chọn đường dẫn lưu báo cáo.
        var duoi_khung = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 46,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(8)
        };

        var dong_nut = new Button { Text = "Đóng", AutoSize = true };
        dong_nut.Click += (_, _) => Close();

        var xuat_nut = new Button { Text = "Lưu tệp PDF...", AutoSize = true };
        xuat_nut.Click += (_, _) => XuatPdf();

        duoi_khung.Controls.Add(dong_nut);
        duoi_khung.Controls.Add(xuat_nut);
        return duoi_khung;
    }
}
