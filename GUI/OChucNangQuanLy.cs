using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace GUI;

// Hiển thị một mục chức năng trên trang chính của ManHinhChinh.cs.
internal sealed class OChucNangQuanLy : Button
{
    private readonly Bitmap _bieu_tuong;
    private readonly Font _nhan_phong = new("Segoe UI", 11);
    private bool _dang_re_chuot, _dang_nhan;

    // TƯ DUY: Khởi tạo thành phần hiển thị của trang chính.
    public OChucNangQuanLy(string nhan, string ky_tu_glyph, Color mau_nhan)
    {
        // Bước 1: Đặt cấu hình control trước khi vẽ nội dung.
        _bieu_tuong = TaoBieuTuong(ky_tu_glyph, mau_nhan);
        Text = nhan;
        Font = _nhan_phong;
        AccessibleName = nhan.Replace('\n', ' ');
        Image = _bieu_tuong;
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
    protected override void OnPaint(PaintEventArgs tham_so)
    {
        Color mau_nen = _dang_nhan ? FlatAppearance.MouseDownBackColor
            : _dang_re_chuot ? FlatAppearance.MouseOverBackColor : BackColor;
        using var co_ve = new SolidBrush(mau_nen);
        tham_so.Graphics.FillRectangle(co_ve, ClientRectangle);
        using var vien = new Pen(FlatAppearance.BorderColor);
        tham_so.Graphics.DrawRectangle(vien, 0, 0, Math.Max(0, Width - 1), Math.Max(0, Height - 1));

        int khoang_cach = LogicalToDeviceUnits(12);
        int nhan_chieu_cao = Font.Height * 2 + LogicalToDeviceUnits(4);
        int bieu_tuong_kich_thuoc = Math.Max(1, Math.Min(LogicalToDeviceUnits(72),
            Math.Min(ClientSize.Width - Padding.Horizontal,
                ClientSize.Height - Padding.Vertical - nhan_chieu_cao - khoang_cach)));
        int nhom_chieu_cao = bieu_tuong_kich_thuoc + khoang_cach + nhan_chieu_cao;
        int tren = Math.Max(Padding.Top, (ClientSize.Height - nhom_chieu_cao) / 2);
        tham_so.Graphics.DrawImage(_bieu_tuong, (ClientSize.Width - bieu_tuong_kich_thuoc) / 2, tren, bieu_tuong_kich_thuoc, bieu_tuong_kich_thuoc);
        var nhan_ranh_gioi = new Rectangle(Padding.Left, tren + bieu_tuong_kich_thuoc + khoang_cach,
            Math.Max(0, ClientSize.Width - Padding.Horizontal), nhan_chieu_cao);
        TextRenderer.DrawText(tham_so.Graphics, Text, Font, nhan_ranh_gioi, Enabled ? ForeColor : SystemColors.GrayText,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(tham_so.Graphics, Rectangle.Inflate(ClientRectangle, -4, -4), ForeColor, mau_nen);
    }

    protected override void OnMouseEnter(EventArgs tham_so)
    {
        _dang_re_chuot = true;
        base.OnMouseEnter(tham_so);
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs tham_so)
    {
        _dang_re_chuot = _dang_nhan = false;
        base.OnMouseLeave(tham_so);
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs tham_so)
    {
        _dang_nhan = tham_so.Button == MouseButtons.Left;
        base.OnMouseDown(tham_so);
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs tham_so)
    {
        _dang_nhan = false;
        base.OnMouseUp(tham_so);
        Invalidate();
    }

    protected override void OnKeyDown(KeyEventArgs tham_so)
    {
        if (tham_so.KeyCode == Keys.Space) _dang_nhan = true;
        base.OnKeyDown(tham_so);
        Invalidate();
    }

    protected override void OnKeyUp(KeyEventArgs tham_so)
    {
        _dang_nhan = false;
        base.OnKeyUp(tham_so);
        Invalidate();
    }

    // TƯ DUY: Nhận mã biểu tượng và màu để tạo hình dùng cho ô chức năng.
    private static Bitmap TaoBieuTuong(string ky_tu_glyph, Color mau_nhan)
    {
        // Bước 1: Vẽ ký tự biểu tượng từ phông đã chọn.
        var bieu_tuong = new Bitmap(72, 72);
        using var do_hoa = Graphics.FromImage(bieu_tuong);
        do_hoa.SmoothingMode = SmoothingMode.AntiAlias;
        do_hoa.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using var mau_nen = new SolidBrush(Color.FromArgb(38, mau_nhan));
        do_hoa.FillEllipse(mau_nen, 3, 3, 66, 66);
        using var mau_chu = new SolidBrush(mau_nhan);
        using var phong = new Font("Segoe MDL2 Assets", 32, GraphicsUnit.Pixel);
        using var can_le = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        do_hoa.DrawString(ky_tu_glyph, phong, mau_chu, new RectangleF(3, 3, 66, 66), can_le);
        return bieu_tuong;
    }

    // TƯ DUY: Giải phóng tài nguyên do điều khiển hoặc màn hình sở hữu.
    protected override void Dispose(bool dang_giai_phong)
    {
        // Bước 1: Chỉ dọn tài nguyên thuộc cửa sổ đang đóng.
        if (dang_giai_phong)
        {
            _bieu_tuong.Dispose();
            _nhan_phong.Dispose();
        }
        base.Dispose(dang_giai_phong);
    }
}
