using System.Drawing.Drawing2D;
using System.Globalization;
using DAO;

namespace GUI;

// Biểu đồ GDI+ chỉ vẽ số liệu đã được BUS tổng hợp, không đọc SQL tại GUI.
internal sealed class StatisticsChart : Control
{
    private static readonly Color[] Palette = [Color.FromArgb(17, 126, 96), Color.FromArgb(48, 113, 184),
        Color.FromArgb(238, 154, 63), Color.FromArgb(146, 87, 164), Color.FromArgb(36, 163, 168),
        Color.FromArgb(207, 91, 103), Color.FromArgb(125, 143, 72), Color.FromArgb(95, 119, 143)];
    private readonly bool _is_pie;
    private StatisticsDashboard? _dashboard;
    private int _metric;

    public StatisticsChart(bool is_pie)
    {
        _is_pie = is_pie;
        Dock = DockStyle.Fill;
        BackColor = Color.White;
        DoubleBuffered = true;
        ResizeRedraw = true;
        AccessibleName = is_pie ? "Biểu đồ tỷ trọng theo kỳ" : "Biểu đồ ngân sách, phụ cấp và thưởng theo kỳ";
    }

    public void SetData(StatisticsDashboard dashboard) { _dashboard = dashboard; Invalidate(); }
    public void SetMetric(int metric) { _metric = Math.Clamp(metric, 0, 2); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (ClientSize.Width < 150 || ClientSize.Height < 70) return;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        if (_dashboard is null) { DrawEmpty(e.Graphics, "Chưa tải số liệu"); return; }
        if (_is_pie) DrawPie(e.Graphics, _dashboard); else DrawBars(e.Graphics, _dashboard);
    }

    private void DrawBars(Graphics graphics, StatisticsDashboard dashboard)
    {
        using var title_font = new Font(Font.FontFamily, Height < 210 ? 9.5f : 11, FontStyle.Bold);
        graphics.DrawString($"{dashboard.Title} · {dashboard.IntervalTitle}", title_font, Brushes.Black,
            new RectangleF(12, 7, Width - 24, 35));
        var active_rows = dashboard.Rows.Where(row => row.First != 0 || row.Second != 0 || row.Third != 0).ToList();
        if (active_rows.Count == 0) { DrawEmpty(graphics, "Không có số liệu trong khoảng ngày đã chọn"); return; }
        bool limited = active_rows.Count > 12;
        var rows = dashboard.Rows.Count <= 12 ? dashboard.Rows : active_rows.TakeLast(12).ToList();
        float maximum = (float)rows.Max(row => Math.Max(row.First, Math.Max(row.Second, row.Third)));
        if (maximum <= 0) { DrawEmpty(graphics, "Không có giá trị dương để vẽ biểu đồ"); return; }
        maximum *= 1.12f;
        float top_drawing_area = Height < 210 ? 38 : 55;
        var drawing_area = new RectangleF(74, top_drawing_area, Math.Max(20, Width - 92), Math.Max(15, Height - top_drawing_area - 65));
        using var grid_pen = new Pen(Color.FromArgb(225, 230, 235));
        using var small_font = new Font(Font.FontFamily, 8);
        using var right_format = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };
        using var center_format = new StringFormat { Alignment = StringAlignment.Center };
        int tick_count = Height < 210 ? 2 : 4;
        for (int tick = 0; tick <= tick_count; tick++)
        {
            float y = drawing_area.Bottom - drawing_area.Height * tick / tick_count;
            graphics.DrawLine(grid_pen, drawing_area.Left, y, drawing_area.Right, y);
            graphics.DrawString(ShortMoney(maximum * tick / tick_count), small_font, Brushes.DimGray, new RectangleF(0, y - 10, 67, 20), right_format);
        }
        float group_width = drawing_area.Width / rows.Count;
        float bar_width = Math.Max(1, Math.Min(25, group_width * .22f));
        for (int index = 0; index < rows.Count; index++)
        {
            var row = rows[index];
            decimal[] amounts = row.Values;
            float center = drawing_area.Left + group_width * (index + .5f);
            for (int text_value = 0; text_value < 3; text_value++)
            {
                float height = Math.Max(0, (float)amounts[text_value] / maximum * drawing_area.Height);
                using var brush = new SolidBrush(Palette[text_value]);
                graphics.FillRectangle(brush, center + (text_value - 1.5f) * bar_width, drawing_area.Bottom - height, bar_width - .5f, height);
            }
            // Thưa nhãn khi nhiều kỳ; bảng phía trên luôn giữ đầy đủ số liệu.
            if (index % Math.Max(1, (int)Math.Ceiling(rows.Count / Math.Max(1f, drawing_area.Width / 65))) == 0)
                graphics.DrawString(row.Label, small_font, Brushes.DimGray, new RectangleF(center - 43, drawing_area.Bottom + 5, 86, 29), center_format);
        }
        string[] labels = dashboard.Columns;
        float legend_width = (Width - 24) / 3f;
        for (int index = 0; index < labels.Length; index++)
        {
            using var brush = new SolidBrush(Palette[index]);
            float x = 12 + index * legend_width;
            graphics.FillRectangle(brush, x, Height - 38, 10, 10);
            graphics.DrawString(labels[index], small_font, Brushes.DimGray, new RectangleF(x + 15, Height - 41, legend_width - 16, 20));
        }
        string note = limited ? "Tối đa 12 nhóm có số liệu · Xem toàn bộ trong bảng"
            : dashboard.Rows.Count > 12 ? $"Các nhóm có số liệu · Đơn vị: {dashboard.Unit}" : $"Đơn vị: {dashboard.Unit}";
        graphics.DrawString(note, small_font, Brushes.Gray, 12, Height - 19);
    }

    private decimal MetricValue(StatisticsDashboardRow row) => row.Values[_metric];

    private void DrawPie(Graphics graphics, StatisticsDashboard dashboard)
    {
        var slices = dashboard.Rows.Select(row => (Name: row.Label, Amount: MetricValue(row)))
            .Where(row => row.Amount > 0).OrderByDescending(row => row.Amount).ToList();
        if (slices.Count == 0) { DrawEmpty(graphics, "Không có giá trị dương trong kỳ đã chọn"); return; }
        bool stacked = Width < 380;
        int legend_capacity = Math.Clamp((int)((stacked ? Height * .45f - 35 : Height - 55) / 17), 2, 8);
        if (slices.Count > legend_capacity)
            slices = slices.Take(legend_capacity - 1).Append((Name: "Khác", Amount: slices.Skip(legend_capacity - 1).Sum(row => row.Amount))).ToList();
        decimal total = slices.Sum(row => row.Amount);
        float diameter = Math.Min(stacked ? Width - 35 : Width * .54f, stacked ? Height * .48f : Height - 48);
        if (diameter < 35) return;
        var pie = new RectangleF(12, 12, diameter, diameter);
        if (stacked) pie.X = (Width - diameter) / 2;
        float origin = -90;
        for (int index = 0; index < slices.Count; index++)
        {
            float sweep_angle = (float)(slices[index].Amount / total * 360);
            using var brush = new SolidBrush(Palette[index]);
            graphics.FillPie(brush, pie.X, pie.Y, pie.Width, pie.Height, origin, sweep_angle);
            origin += sweep_angle;
        }
        using var small_font = new Font(Font.FontFamily, 8.5f);
        float legend_x = stacked ? 10 : pie.Right + 15;
        float legend_y = stacked ? pie.Bottom + 10 : 20;
        float row_height = Math.Min(23, Math.Max(13, (Height - legend_y - 30) / slices.Count));
        for (int index = 0; index < slices.Count; index++)
        {
            using var brush = new SolidBrush(Palette[index]);
            float y = legend_y + index * row_height;
            graphics.FillRectangle(brush, legend_x, y + 3, 10, 10);
            graphics.DrawString($"{slices[index].Name}: {slices[index].Amount / total:P1}", small_font, Brushes.DimGray,
                new RectangleF(legend_x + 16, y, Width - legend_x - 20, row_height));
        }
        graphics.DrawString($"Tổng: {total.ToString(dashboard.NumberFormat)} {dashboard.Unit}", small_font, Brushes.DimGray, 12, Height - 21);
    }

    private void DrawEmpty(Graphics graphics, string text)
    {
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        graphics.DrawString(text, Font, Brushes.Gray, new RectangleF(12, 40, Width - 24, Height - 50), format);
    }

    private static string ShortMoney(float amount) => amount switch
    {
        >= 1_000_000_000 => (amount / 1_000_000_000).ToString("0.#", CultureInfo.CurrentCulture) + " tỷ",
        >= 1_000_000 => (amount / 1_000_000).ToString("0.#", CultureInfo.CurrentCulture) + " tr",
        >= 1_000 => (amount / 1_000).ToString("0.#", CultureInfo.CurrentCulture) + " nghìn",
        _ => amount.ToString("0", CultureInfo.CurrentCulture)
    };
}
