using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace GUI;

// Hiển thị một mục chức năng trên trang chính của ManHinhChinh.cs.
internal sealed class ManagementMenuTile : Button
{
    private readonly Bitmap _icon;
    private readonly Font _label_font = new("Segoe UI", 11);
    private bool _hovered, _pressed;

    // TƯ DUY: Khởi tạo thành phần hiển thị của trang chính.
    public ManagementMenuTile(string label, string glyph, Color accent)
    {
        // Bước 1: Đặt cấu hình control trước khi vẽ nội dung.
        _icon = CreateIcon(glyph, accent);
        Text = label;
        Font = _label_font;
        AccessibleName = label.Replace('\n', ' ');
        Image = _icon;
        ImageAlign = ContentAlignment.MiddleCenter;
        TextAlign = ContentAlignment.MiddleCenter;
        TextImageRelation = TextImageRelation.ImageAboveText;
        UseVisualStyleBackColor = false;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 1;
        FlatAppearance.BorderColor = Color.FromArgb(65, 88, 107);
        FlatAppearance.MouseOverBackColor = Color.FromArgb(58, 82, 103);
        FlatAppearance.MouseDownBackColor = Color.FromArgb(49, 71, 90);
        BackColor = Color.FromArgb(44, 65, 83);
        ForeColor = Color.White;
        Cursor = Cursors.Hand;
        Dock = DockStyle.Fill;
        Margin = new Padding(8);
        Padding = new Padding(10);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    // Dùng cùng một vùng bieu_tuong và hai dòng chữ cho mọi ô; nhãn một dòng không làm lệch bieu_tuong.
    protected override void OnPaint(PaintEventArgs args)
    {
        Color background_color = _pressed ? FlatAppearance.MouseDownBackColor
            : _hovered ? FlatAppearance.MouseOverBackColor : BackColor;
        using var brush = new SolidBrush(background_color);
        args.Graphics.FillRectangle(brush, ClientRectangle);
        using var border = new Pen(FlatAppearance.BorderColor);
        args.Graphics.DrawRectangle(border, 0, 0, Math.Max(0, Width - 1), Math.Max(0, Height - 1));

        int gap = LogicalToDeviceUnits(12);
        int label_height = Font.Height * 2 + LogicalToDeviceUnits(4);
        int icon_size = Math.Max(1, Math.Min(LogicalToDeviceUnits(72),
            Math.Min(ClientSize.Width - Padding.Horizontal,
                ClientSize.Height - Padding.Vertical - label_height - gap)));
        int group_height = icon_size + gap + label_height;
        int top = Math.Max(Padding.Top, (ClientSize.Height - group_height) / 2);
        args.Graphics.DrawImage(_icon, (ClientSize.Width - icon_size) / 2, top, icon_size, icon_size);
        var label_bounds = new Rectangle(Padding.Left, top + icon_size + gap,
            Math.Max(0, ClientSize.Width - Padding.Horizontal), label_height);
        TextRenderer.DrawText(args.Graphics, Text, Font, label_bounds, Enabled ? ForeColor : SystemColors.GrayText,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(args.Graphics, Rectangle.Inflate(ClientRectangle, -4, -4), ForeColor, background_color);
    }

    protected override void OnMouseEnter(EventArgs args)
    {
        _hovered = true;
        base.OnMouseEnter(args);
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs args)
    {
        _hovered = _pressed = false;
        base.OnMouseLeave(args);
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs args)
    {
        _pressed = args.Button == MouseButtons.Left;
        base.OnMouseDown(args);
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs args)
    {
        _pressed = false;
        base.OnMouseUp(args);
        Invalidate();
    }

    protected override void OnKeyDown(KeyEventArgs args)
    {
        if (args.KeyCode == Keys.Space) _pressed = true;
        base.OnKeyDown(args);
        Invalidate();
    }

    protected override void OnKeyUp(KeyEventArgs args)
    {
        _pressed = false;
        base.OnKeyUp(args);
        Invalidate();
    }

    // TƯ DUY: Nhận mã biểu tượng và màu để tạo hình dùng cho ô chức năng.
    private static Bitmap CreateIcon(string glyph, Color accent)
    {
        // Bước 1: Vẽ ký tự biểu tượng từ phông đã chọn.
        var icon = new Bitmap(72, 72);
        using var graphics = Graphics.FromImage(icon);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using var background_color = new SolidBrush(Color.FromArgb(38, accent));
        graphics.FillEllipse(background_color, 3, 3, 66, 66);
        using var text_color = new SolidBrush(accent);
        using var font = new Font("Segoe MDL2 Assets", 32, GraphicsUnit.Pixel);
        using var alignment = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        graphics.DrawString(glyph, font, text_color, new RectangleF(3, 3, 66, 66), alignment);
        return icon;
    }

    // TƯ DUY: Giải phóng tài nguyên do điều khiển hoặc màn hình sở hữu.
    protected override void Dispose(bool disposing)
    {
        // Bước 1: Chỉ dọn tài nguyên thuộc cửa sổ đang đóng.
        if (disposing)
        {
            _icon.Dispose();
            _label_font.Dispose();
        }
        base.Dispose(disposing);
    }
}
