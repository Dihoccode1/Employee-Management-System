using System.Drawing.Drawing2D;

namespace GUI;

// Vẽ phần tên hệ thống ở trang chính do ManHinhChinh.cs tạo.
internal sealed class ManagementMenuHeader : Panel
{
    // TƯ DUY: Khởi tạo thành phần hiển thị của trang chính.
    public ManagementMenuHeader()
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
    protected override void OnPaint(PaintEventArgs args)
    {
        // Bước 1: Đọc kích thước và vẽ nền trước các nhãn.
        base.OnPaint(args);
        int height = ClientSize.Height;
        int brand_width = ClientSize.Width / 4;
        var graphics = args.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        // Dải cong nối phần thương hiệu với nền xanh của menu.
        using var path = new GraphicsPath();
        path.AddLine(0, 0, 44, 0);
        path.AddBezier(44, 0, 92, height - 12, brand_width - 62, height - 60, brand_width, height);
        path.AddLine(brand_width, height, 0, height);
        path.CloseFigure();

        using var dark_blue = new SolidBrush(Color.FromArgb(36, 54, 71));
        graphics.FillPath(dark_blue, path);
        DrawLabels(graphics, height, brand_width);
    }

    // TƯ DUY: Nhận vùng vẽ và kích thước để hiện tên ứng dụng.
    private void DrawLabels(Graphics graphics, int height, int brand_width)
    {
        // Bước 1: Vẽ dấu màu và hai dòng chữ ở vị trí đã thiết kế.
        using var accent = new SolidBrush(Color.FromArgb(102, 224, 207));
        graphics.FillEllipse(accent, 25, height - 48, 14, 14);

        using var brand_font = new Font("Segoe UI", 19, FontStyle.Bold);
        TextRenderer.DrawText(graphics, "QLNS", brand_font,
            new Rectangle(48, height - 63, 120, 44), Color.White,
            TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        using var title_font = new Font("Segoe UI Light", 29);
        TextRenderer.DrawText(graphics, "Hệ thống quản lý nhân sự", title_font,
            new Rectangle(brand_width + 10, 0, Math.Max(0, ClientSize.Width - brand_width - 36), height),
            Color.FromArgb(36, 54, 71), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }
}
