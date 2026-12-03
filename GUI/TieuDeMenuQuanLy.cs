using System.Drawing.Drawing2D;

namespace GUI;

// Vẽ phần tên hệ thống ở trang chính do ManHinhChinh.cs tạo.
internal sealed class TieuDeMenuQuanLy : Panel
{
    // TƯ DUY: Khởi tạo thành phần hiển thị của trang chính.
    public TieuDeMenuQuanLy()
    {
        // Bước 1: Đặt cấu hình điều khiển trước khi vẽ nội dung.
        BackColor = Color.FromArgb(247, 249, 251);
        Dock = DockStyle.Fill;
        Margin = Padding.Empty;
        DoubleBuffered = true;
        // Vẽ lại toàn bộ tiêu đề khi đổi kích thước để chữ và đường cong không để lại nét cũ.
        ResizeRedraw = true;
        AccessibleName = "Hệ thống quản lý nhân sự";
    }

    // TƯ DUY: Nhận bề mặt vẽ để vẽ phần đầu của menu chính.
    protected override void OnPaint(PaintEventArgs tham_so)
    {
        // Bước 1: Đọc kích thước và vẽ nền trước các nhãn.
        base.OnPaint(tham_so);
        int chieu_cao = ClientSize.Height;
        int thuong_hieu_chieu_rong = ClientSize.Width / 4;
        var do_hoa = tham_so.Graphics;
        do_hoa.SmoothingMode = SmoothingMode.AntiAlias;

        // Dải cong nối phần thương hiệu với nền xanh của menu.
        using var duong_dan = new GraphicsPath();
        duong_dan.AddLine(0, 0, 44, 0);
        duong_dan.AddBezier(44, 0, 92, chieu_cao - 12, thuong_hieu_chieu_rong - 62, chieu_cao - 60, thuong_hieu_chieu_rong, chieu_cao);
        duong_dan.AddLine(thuong_hieu_chieu_rong, chieu_cao, 0, chieu_cao);
        duong_dan.CloseFigure();

        using var xanh_dam = new SolidBrush(Color.FromArgb(36, 54, 71));
        do_hoa.FillPath(xanh_dam, duong_dan);
        VeCacNhan(do_hoa, chieu_cao, thuong_hieu_chieu_rong);
    }

    // TƯ DUY: Nhận vùng vẽ và kích thước để hiện tên ứng dụng.
    private void VeCacNhan(Graphics do_hoa, int chieu_cao, int thuong_hieu_chieu_rong)
    {
        // Bước 1: Vẽ dấu màu và hai dòng chữ ở vị trí đã thiết kế.
        using var mau_nhan = new SolidBrush(Color.FromArgb(102, 224, 207));
        do_hoa.FillEllipse(mau_nhan, 25, chieu_cao - 48, 14, 14);

        using var thuong_hieu_phong = new Font("Segoe UI", 19, FontStyle.Bold);
        TextRenderer.DrawText(do_hoa, "QLNS", thuong_hieu_phong,
            new Rectangle(48, chieu_cao - 63, 120, 44), Color.White,
            TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        using var tieu_de_phong = new Font("Segoe UI Light", 29);
        TextRenderer.DrawText(do_hoa, "Hệ thống quản lý nhân sự", tieu_de_phong,
            new Rectangle(thuong_hieu_chieu_rong + 10, 0, Math.Max(0, ClientSize.Width - thuong_hieu_chieu_rong - 36), chieu_cao),
            Color.FromArgb(36, 54, 71), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }
}
