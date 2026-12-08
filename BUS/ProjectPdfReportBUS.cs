using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using DAO;

namespace BUS;

/// <summary>
/// Xuất báo cáo thống kê dự án ra tệp PDF 1.4 nhúng font TrueType Unicode (CIDFontType2 + ToUnicode)
/// giúp chữ tiếng Việt có dấu hiển thị rõ nét, đọc và tìm kiếm được trên mọi trình xem PDF [D7].
/// </summary>
// Chuyển dữ liệu thống kê thành PDF từ HopThoaiXemBaoCaoDuAn.cs.
public sealed class ProjectPdfReportBUS
{
    private const float PageWidth = 595f;
    private const float PageHeight = 842f;
    private const float MarginX = 42f;
    private const float TopY = 795f;
    private const float BottomMarginY = 50f;

    // Tái sử dụng bộ dựng PDF và font Unicode cho hồ sơ nhân viên, dự án và chi tiết dự án.
    internal void ExportRecordDetailsToPdf(string file_path, RecordDetailsReport report)
    {
        var (regular, bold) = ResolveUnicodeFonts();
        var writer = new PdfDocumentBuilder(TrueTypeFontInfo.Load(regular), TrueTypeFontInfo.Load(bold),
            PageWidth, PageHeight, MarginX, TopY, BottomMarginY);
        writer.DrawCenteredText(report.Title, 15f, true, 27f);
        writer.DrawRecordSubtitle(report.Subtitle);
        foreach (var section in report.Sections) writer.DrawRecordDetailsSection(section, report.RecordId);
        File.WriteAllBytes(file_path, writer.BuildPdfBytes());
    }

    public void ExportPayrollDetailsToPdf(string file_path, PayrollDetailsReport report)
    {
        if (string.IsNullOrWhiteSpace(file_path)) throw new ArgumentException("Chọn đường dẫn PDF.");
        ArgumentNullException.ThrowIfNull(report);
        var (regular, bold) = ResolveUnicodeFonts();
        var writer = new PdfDocumentBuilder(TrueTypeFontInfo.Load(regular), TrueTypeFontInfo.Load(bold),
            PageWidth, PageHeight, MarginX, TopY, BottomMarginY);
        var payroll_record = report.Payroll;
        var culture = CultureInfo.GetCultureInfo("vi-VN");
        var annual=report.AnnualSummary;
        if(annual is null)
        {
            writer.DrawCenteredText("BẢNG LƯƠNG CHI TIẾT", 16f, true, 25f);
            writer.DrawWrappedText($"Bảng lương: {payroll_record.Id} | Kỳ: {payroll_record.SalaryMonth:00}/{payroll_record.SalaryYear} - Quý {payroll_record.SalaryQuarter}");
            writer.DrawWrappedText($"Nhân viên: {payroll_record.EmployeeName} | Mã nhân viên: {payroll_record.EmployeeId}");
            writer.DrawWrappedText($"Chấm công tháng: {payroll_record.MonthlyAttendanceId} | Ngày công: {payroll_record.WorkDays.ToString("0.##", culture)}");
            writer.DrawWrappedText($"Lương cơ bản: {payroll_record.BaseSalary.ToString("#,##0.##", culture)} đ | Trạng thái: {payroll_record.Status}");
        }
        else
        {
            writer.DrawCenteredText("BẢNG LƯƠNG "+annual.PeriodLabel.ToUpperInvariant(),16f,true,25f);
            writer.DrawWrappedText($"Nhân viên: {annual.EmployeeName} | Mã nhân viên: {annual.EmployeeId}");
            writer.DrawWrappedText($"Kỳ lương: {annual.PeriodLabel} | Đã có: {annual.MonthCount}/{annual.ExpectedMonthCount} tháng | Tổng ngày công: {annual.WorkDays.ToString("0.##",culture)}");
        }
        writer.DrawWrappedText(report.SourceNote);
        foreach (var component in report.Components) writer.DrawSalaryComponents(component, annual is null?payroll_record.Id:annual.PeriodLabel);
        File.WriteAllBytes(file_path, writer.BuildPdfBytes());
    }

    // Các báo cáo bổ sung dùng đúng nhãn/đơn vị của bảng, không gán thành ngân sách dự án.
    public void ExportDashboardToPdf(string file_path, StatisticsDashboard dashboard)
    {
        if (string.IsNullOrWhiteSpace(file_path)) throw new ArgumentException("Chọn đường dẫn PDF.");
        ArgumentNullException.ThrowIfNull(dashboard);
        var (regular_path, bold_font_path) = ResolveUnicodeFonts();
        var writer = new PdfDocumentBuilder(TrueTypeFontInfo.Load(regular_path), TrueTypeFontInfo.Load(bold_font_path),
            PageWidth, PageHeight, MarginX, TopY, BottomMarginY);
        writer.DrawCenteredText("BÁO CÁO THỐNG KÊ", 15f, true, 20f);
        writer.DrawText(dashboard.Title, 12f, true, 20f);
        writer.DrawText($"Từ {dashboard.FromDate:dd/MM/yyyy} đến {dashboard.ToDate:dd/MM/yyyy} · Đơn vị: {dashboard.Unit}", 10f, false, 18f);
        writer.DrawWrappedText(dashboard.DateBasis);
        writer.DrawDashboardTable(dashboard);
        File.WriteAllBytes(file_path, writer.BuildPdfBytes());
    }

    // TƯ DUY: Nhận đường dẫn và dữ liệu thống kê, tạo tep PDF.
    public void ExportSummaryToPdf(string file_path, ProjectStatisticsSummary summary)
    {
        // Bước 1: Kiểm tra đầu vào và nạp phông đủ ký tự tiếng Việt.
        if (string.IsNullOrWhiteSpace(file_path))
            throw new ArgumentException("Đường dẫn tệp PDF không được để trống.");
        ArgumentNullException.ThrowIfNull(summary);

        (string regular_path, string bold_font_path) = ResolveUnicodeFonts();
        var regular_font = TrueTypeFontInfo.Load(regular_path);
        var bold_font = TrueTypeFontInfo.Load(bold_font_path);

        var writer = new PdfDocumentBuilder(regular_font, bold_font, PageWidth, PageHeight, MarginX, TopY, BottomMarginY);

        // Phần đầu báo cáo
        writer.DrawCenteredText("BÁO CÁO THỐNG KÊ DỰ ÁN THEO KỲ", 15f, use_bold: true, space_after: 18f);
        writer.DrawText($"Kỳ lọc: {summary.PeriodTitle}", 10.5f, use_bold: true, space_after: 15f);
        writer.DrawText($"Tiêu chí nhóm ngân sách: {summary.BudgetCriterionTitle}   |   Ngày lập: {summary.GeneratedAt:dd/MM/yyyy HH:mm}", 9.5f, use_bold: false, space_after: 20f);

        DrawReportTables(writer, summary);

        string? parent_dir = Path.GetDirectoryName(file_path);
        if (!string.IsNullOrWhiteSpace(parent_dir))
            Directory.CreateDirectory(parent_dir);

        File.WriteAllBytes(file_path, writer.BuildPdfBytes());
    }

    // TƯ DUY: Nhận dữ liệu thống kê và bộ vẽ, đưa ba bảng vào báo cáo.
    private static void DrawReportTables(PdfDocumentBuilder writer, ProjectStatisticsSummary summary)
    {
        // Bước 1: Vẽ ngân sách, phụ cấp và thưởng theo thứ tự hiển thị.
        // Bảng 1: Thống kê tổng ngân sách dự án
        writer.DrawSectionTable(
            section_title: $"1. Thống kê tổng ngân sách dự án (nhóm theo {summary.BudgetCriterionTitle})",
            name_header: summary.BudgetCriterionTitle,
            count_header: "Số dự án",
            amount_header: "Tổng ngân sách (VNĐ)",
            rows: summary.BudgetRows,
            total_amount: summary.TotalBudget);

        // Bảng 2: Thống kê phụ cấp dự án
        writer.DrawSectionTable(
            section_title: "2. Thống kê phụ cấp dự án (tổng hợp từ Chi tiết dự án)",
            name_header: "Dự án",
            count_header: "Số chi tiết",
            amount_header: "Tổng phụ cấp (VNĐ)",
            rows: summary.AllowanceRows,
            total_amount: summary.TotalAllowance);

        // Bảng 3: Thống kê tiền thưởng dự án
        writer.DrawSectionTable(
            section_title: "3. Thống kê tiền thưởng dự án (tổng hợp từ Chi tiết dự án)",
            name_header: "Dự án",
            count_header: "Số chi tiết",
            amount_header: "Tổng thưởng (VNĐ)",
            rows: summary.BonusRows,
            total_amount: summary.TotalBonus);
    }

    // TƯ DUY: Tìm và trả về đường dẫn phông thường, phông đậm.
    private static (string Regular, string Bold) ResolveUnicodeFonts()
    {
        // Bước 1: Duyệt danh sách phông theo thứ tự ưu tiên trên Windows.
        string fonts_dir = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        if (string.IsNullOrWhiteSpace(fonts_dir))
            fonts_dir = @"C:\Windows\Fonts";

        (string Regular, string Bold)[] candidates =
        [
            ("tahoma.ttf", "tahomabd.ttf"),
            ("arial.ttf", "arialbd.ttf"),
            ("segoeui.ttf", "segoeuib.ttf"),
            ("times.ttf", "timesbd.ttf")
        ];

        foreach ((string reg_name, string bold_name) in candidates)
        {
            string regular_path = Path.Combine(fonts_dir, reg_name);
            if (!File.Exists(regular_path))
                continue;

            string bold_font_path = Path.Combine(fonts_dir, bold_name);
            return (regular_path, File.Exists(bold_font_path) ? bold_font_path : regular_path);
        }

        throw new InvalidOperationException("Không tìm thấy font TrueType hỗ trợ tiếng Việt (Tahoma/Arial/Segoe UI) trong thư mục Font của Windows.");
    }

    // Dựng trang PDF và gắn phông cho XuatBaoCaoDuAnPDFBUS.cs.
    private sealed class PdfDocumentBuilder
    {
        private readonly TrueTypeFontInfo _regular;
        private readonly TrueTypeFontInfo _bold;
        private readonly float _page_width;
        private readonly float _page_height;
        private readonly float _margin_x;
        private readonly float _top_y;
        private readonly float _bottom_y;
        private readonly float _content_width;
        private readonly List<StringBuilder> _pages = [];
        private float _cursor_y;

        // TƯ DUY: Nhận phông và kích thước để khởi tạo bộ vẽ trang.
        public PdfDocumentBuilder(
            TrueTypeFontInfo regular,
            TrueTypeFontInfo bold,
            float page_width,
            float page_height,
            float margin_x,
            float top_y,
            float bottom_y)
        {
            // Bước 1: Giữ thông số trình bày trước khi tạo trang đầu.
            _regular = regular;
            _bold = bold;
            _page_width = page_width;
            _page_height = page_height;
            _margin_x = margin_x;
            _top_y = top_y;
            _bottom_y = bottom_y;
            _content_width = page_width - (margin_x * 2);
            AddNewPage();
        }

        private StringBuilder CurrentStream => _pages[^1];

        // TƯ DUY: Tạo trang và đặt lại vị trí ghi đầu trang.
        private void AddNewPage()
        {
            // Bước 1: Mỗi trang có luồng lệnh vẽ riêng.
            _pages.Add(new StringBuilder());
            _cursor_y = _top_y;
        }

        // TƯ DUY: Nhận chiều cao cần dùng và thêm trang nếu thiếu chỗ.
        private void EnsureSpace(float needed_height)
        {
            // Bước 1: So sánh với lề cuối trang trước khi ghi nội dung.
            if (_cursor_y - needed_height < _bottom_y)
                AddNewPage();
        }

        // TƯ DUY: Nhận chuỗi và cỡ chữ để vẽ ở giữa trang.
        public void DrawCenteredText(string text, float font_size, bool use_bold, float space_after)
        {
            // Bước 1: Đo độ rộng nội dung để tính tọa độ bắt đầu.
            EnsureSpace(space_after + 6f);
            TrueTypeFontInfo font = use_bold ? _bold : _regular;
            float width = font.MeasureWidth(text, font_size);
            float x = Math.Max(_margin_x, (_page_width - width) / 2f);
            EmitText(x, _cursor_y, text, font_size, use_bold);
            _cursor_y -= space_after;
        }

        // TƯ DUY: Nhận văn bản, cỡ chữ và khoảng cách để vẽ dòng.
        public void DrawText(string text, float font_size, bool use_bold, float space_after)
        {
            // Bước 1: Giữ lề trái rồi dịch vị trí xuống sau khi ghi.
            EnsureSpace(space_after + 6f);
            EmitText(_margin_x, _cursor_y, text, font_size, use_bold);
            _cursor_y -= space_after;
        }

        // TƯ DUY: Nhận tiêu đề, các dòng và tổng để vẽ một bảng.
        public void DrawWrappedText(string text)
        {
            string row = "";
            foreach (string from in text.Split(' '))
            {
                string candidate = string.IsNullOrEmpty(row) ? from : row + " " + from;
                if (_regular.MeasureWidth(candidate, 9f) > _content_width && row.Length > 0)
                {
                    DrawText(row, 9f, false, 14f);
                    row = from;
                }
                else row = candidate;
            }
            if (row.Length > 0) DrawText(row, 9f, false, 20f);
        }

        public void DrawRecordSubtitle(string text)
        {
            foreach (string line in WrapDetailsText(text, _regular, 9.5f, _content_width))
                DrawText(line, 9.5f, false, 16f);
            _cursor_y -= 10f;
        }

        // Bảng nhãn/giá trị tự xuống dòng và chia trang, không cắt bằng dấu ba chấm.
        public void DrawRecordDetailsSection(RecordDetailsSection section, string record_id)
        {
            const float label_width = 150f, font_size = 9.5f, line_height = 13f, padding = 7f;
            var fields = section.Fields.Select(field => (
                Labels: WrapDetailsText(field.Label, _bold, font_size, label_width - padding * 2),
                Values: WrapDetailsText(field.Value, _regular, font_size, _content_width - label_width - padding * 2))).ToList();
            float full_height = WrapDetailsText(section.Title, _bold, 10f, _content_width - 16f).Count * line_height + 12f
                + fields.Sum(field => Math.Max(field.Labels.Count, field.Values.Count) * line_height + padding * 2) + 14f;
            // Giữ trọn một nhóm/công việc trên cùng trang nếu nhóm đó vừa một trang A4.
            if (full_height <= _top_y - _bottom_y) EnsureSpace(full_height);
            void Header(bool continued)
            {
                EnsureSpace(55f);
                var lines = WrapDetailsText(section.Title + (continued ? $" (tiếp - {record_id})" : ""),
                    _bold, 10f, _content_width - 16f);
                float height = lines.Count * line_height + 12f;
                EnsureSpace(height + 30f);
                DrawRowBackground(_cursor_y - height, height, true);
                for (int index = 0; index < lines.Count; index++)
                    EmitText(_margin_x + 8, _cursor_y - 15 - index * line_height, lines[index], 10f, true);
                _cursor_y -= height;
            }
            Header(false);
            foreach (var field in fields)
            {
                var labels = field.Labels;
                var values = field.Values;
                int line_count = Math.Max(labels.Count, values.Count), offset = 0;
                while (offset < line_count)
                {
                    int available = (int)((_cursor_y - _bottom_y - padding * 2) / line_height);
                    if (available < 1) { AddNewPage(); Header(true); continue; }
                    int take = Math.Min(available, line_count - offset);
                    float height = take * line_height + padding * 2;
                    float bottom = _cursor_y - height;
                    CurrentStream.AppendFormat(CultureInfo.InvariantCulture,
                        "0.45 w 0.78 0.82 0.86 RG {0:0.##} {1:0.##} {2:0.##} {3:0.##} re S {4:0.##} {1:0.##} {5:0.##} {3:0.##} re S 0 0 0 RG\n",
                        _margin_x, bottom, label_width, height, _margin_x + label_width, _content_width - label_width);
                    for (int index = 0; index < take; index++)
                    {
                        float y = _cursor_y - padding - font_size - index * line_height;
                        if (offset + index < labels.Count) EmitText(_margin_x + padding, y, labels[offset + index], font_size, true);
                        if (offset + index < values.Count) EmitText(_margin_x + label_width + padding, y, values[offset + index], font_size, false);
                    }
                    _cursor_y = bottom;
                    offset += take;
                }
            }
            _cursor_y -= 14f;
        }

        private static List<string> WrapDetailsText(string text, TrueTypeFontInfo font, float font_size, float width)
        {
            var lines = new List<string>();
            foreach (string paragraph in text.Replace("\r\n", "\n").Replace('\r', '\n')
                .Replace('—', '-').Replace('–', '-').Replace('‑', '-').Split('\n'))
            {
                string line = "";
                foreach (char character in paragraph)
                {
                    if (line.Length > 0 && font.MeasureWidth(line + character, font_size) > width)
                    {
                        int gap = line.LastIndexOf(' ');
                        if (gap > 0) { lines.Add(line[..gap]); line = line[(gap + 1)..]; }
                        else { lines.Add(line); line = ""; }
                    }
                    line += character;
                }
                lines.Add(line);
            }
            return lines;
        }

        // Giữ toàn bộ dòng giải thích, kể cả nhiều dự án và lý do dài nhiều trang.
        public void DrawSalaryComponents(PayrollReportRow component, string payroll_id)
        {
            const float font = 9.5f, row_height = 12.5f, header_height = 20f;
            var rows = new List<string>();
            foreach (string segment in component.Content.Replace("\r\n", "\n").Split('\n'))
            {
                string row = "";
                // Ngắt theo ký tự khi một mã/từ quá dài; không cắt bỏ phần cuối.
                foreach (char character in segment)
                {
                    if (_regular.MeasureWidth(row + character, font) > _content_width - 16 && row.Length > 0)
                    {
                        int gap = row.LastIndexOf(' ');
                        if (gap > 0) { rows.Add(row[..gap]); row = row[(gap + 1)..]; }
                        else { rows.Add(row); row = ""; }
                    }
                    row += character;
                }
                rows.Add(row);
            }
            float vertical_align = header_height + 11f + rows.Count * row_height + 6f;
            // Một khoản dài hơn cả trang bắt đầu ngay ở chỗ còn trống, tránh trang đầu rỗng.
            if (vertical_align <= _top_y - _bottom_y) EnsureSpace(vertical_align);
            void DrawTitle(bool next)
            {
                string name = component.ComponentName + (next ? $" (tiếp - {payroll_id})" : "");
                string amount = component.Amount.ToString("#,##0.##", CultureInfo.GetCultureInfo("vi-VN")) + " đ";
                float amount_width = _bold.MeasureWidth(amount, 10f);
                DrawRowBackground(_cursor_y - header_height, header_height, true);
                EmitText(_margin_x + 6, _cursor_y - 14, name, 10f, true);
                EmitText(_margin_x + _content_width - amount_width - 6, _cursor_y - 14, amount, 10f, true);
                _cursor_y -= header_height + 11f;
            }
            // Luôn giữ tiêu đề và ít nhất một dòng nội dung trên cùng trang.
            EnsureSpace(header_height + row_height * 2);
            DrawTitle(false);
            for (int i = 0; i < rows.Count; i++)
            {
                // Giữ các dòng của cùng một dự án/chứng từ trên cùng trang nếu đủ chỗ.
                int group_row_count = 1;
                if (i == 0 || rows[i - 1].Length == 0)
                    while (i + group_row_count < rows.Count && rows[i + group_row_count].Length > 0) group_row_count++;
                float group_height = group_row_count * row_height;
                bool needs_group_change = group_height <= _top_y - _bottom_y - header_height - 11f && _cursor_y - group_height < _bottom_y;
                if (_cursor_y - row_height < _bottom_y || needs_group_change)
                {
                    AddNewPage();
                    DrawTitle(true);
                }
                EmitText(_margin_x + 8, _cursor_y, rows[i], font, false);
                _cursor_y -= row_height;
            }
            _cursor_y -= 6f;
        }

        public void DrawDashboardTable(StatisticsDashboard dashboard)
        {
            const float row_height = 24f;
            float[] widths = [150f, (_content_width - 150) / 3, (_content_width - 150) / 3, (_content_width - 150) / 3];
            string[] headers = [dashboard.GroupHeader, .. dashboard.Columns];
            EnsureSpace(row_height * 3);
            DrawTableHeader(widths, headers, row_height);
            foreach (var row in dashboard.Rows)
            {
                if (_cursor_y - row_height < _bottom_y)
                {
                    AddNewPage();
                    DrawTableHeader(widths, headers, row_height);
                }
                DrawTableRow(widths, [row.Label, .. row.Values.Select(value => value.ToString(dashboard.NumberFormat, CultureInfo.InvariantCulture))], row_height, false, false);
            }
            if (_cursor_y - row_height < _bottom_y) { AddNewPage(); DrawTableHeader(widths, headers, row_height); }
            DrawTableRow(widths, ["TỔNG CỘNG", .. dashboard.RangeTotals.Select(value => value.ToString(dashboard.NumberFormat, CultureInfo.InvariantCulture))], row_height, true, true);
        }

        public void DrawSectionTable(
            string section_title,
            string name_header,
            string count_header,
            string amount_header,
            IReadOnlyList<ProjectStatisticsRow> rows,
            decimal total_amount)
        {
            // Bước 1: Đặt độ rộng cột và giữ chỗ cho tiêu đề trước khi vẽ.
            const float row_height = 20f;
            float[] col_widths = [42f, 240f, 100f, _content_width - 382f];

            EnsureSpace(row_height * 3 + 22f);
            EmitText(_margin_x, _cursor_y, section_title, 11f, use_bold: true);
            _cursor_y -= 14f;

            DrawTableHeader(col_widths, ["STT", name_header, count_header, amount_header], row_height);

            DrawSectionRows(rows, col_widths, row_height, name_header, count_header, amount_header);

            DrawSectionTotal(rows, col_widths, row_height, total_amount);
        }

        // TƯ DUY: Nhận tiêu đề cột và vẽ hàng đầu bảng.

        // TƯ DUY: Nhận dữ liệu và tổng tiền để vẽ dòng tổng cuối bảng.
        private void DrawSectionTotal(IReadOnlyList<ProjectStatisticsRow> rows, float[] col_widths,
            float row_height, decimal total_amount)
        {
            // Bước 1: Cộng số bản ghi rồi vẽ dòng nổi bật.
            EnsureSpace(row_height + 10f);
            int total_count = 0;
            foreach (ProjectStatisticsRow row in rows)
                total_count += row.ItemCount;

            DrawTableRow(
                col_widths,
                ["", "TỔNG CỘNG", total_count.ToString("N0", CultureInfo.InvariantCulture), total_amount.ToString("N0", CultureInfo.InvariantCulture)],
                row_height,
                bold_row: true,
                fill_gray: true);

            _cursor_y -= 16f;
        }


        // TƯ DUY: Nhận vị trí dòng và tô nền khi cần.
        private void DrawRowBackground(float bottom_y, float row_height, bool fill_gray)
        {
            // Bước 1: Chỉ tô màu nền nếu dòng được đánh dấu nổi bật.
            if (fill_gray)
            {
                CurrentStream.AppendFormat(
                    CultureInfo.InvariantCulture,
                    "0.93 0.95 0.97 rg {0:0.##} {1:0.##} {2:0.##} {3:0.##} re f 0 0 0 rg\n",
                    _margin_x, bottom_y, _content_width, row_height);
            }
        }


        // TƯ DUY: Nhận dòng thống kê và số thứ tự, vẽ một dòng dữ liệu đúng định dạng.
        private void DrawSectionDataRow(ProjectStatisticsRow row, int row_number, float[] col_widths, float row_height)
        {
            // Bước 1: Định dạng số lượng và số tiền theo định dạng bảng.
            DrawTableRow(
                col_widths,
                [
                    row_number.ToString(CultureInfo.InvariantCulture),
                    row.GroupName,
                    row.ItemCount.ToString("N0", CultureInfo.InvariantCulture),
                    row.Amount.ToString("N0", CultureInfo.InvariantCulture)
                ],
                row_height,
                bold_row: false,
                fill_gray: false);
        }

        // TƯ DUY: Nhận tiêu đề cột và vẽ hàng đầu bảng.
        private void DrawTableHeader(float[] col_widths, string[] headers, float row_height)
        {
            // Bước 1: Dùng chữ đậm và nền xám cho hàng tiêu đề.
            // Bước 1: Dùng chữ đậm và nền xám cho hàng tiêu đề.
            DrawTableRow(col_widths, headers, row_height, bold_row: true, fill_gray: true);
        }

        // TƯ DUY: Nhận các ô và kiểu trình bày để vẽ một hàng.
        private void DrawTableRow(float[] col_widths, string[] cells, float row_height, bool bold_row, bool fill_gray)
        {
            // Bước 1: Vẽ nền nếu cần rồi căn nội dung bên trong đường viền.
            float bottom_y = _cursor_y - row_height;
            float x = _margin_x;

            DrawRowBackground(bottom_y, row_height, fill_gray);

            CurrentStream.Append("0.55 w 0.35 0.38 0.42 RG ");
            for (int c = 0; c < col_widths.Length; c++)
            {
                float w = col_widths[c];
                CurrentStream.AppendFormat(
                    CultureInfo.InvariantCulture,
                    "{0:0.##} {1:0.##} {2:0.##} {3:0.##} re S\n",
                    x, bottom_y, w, row_height);

                TrueTypeFontInfo font = bold_row ? _bold : _regular;
                DrawCellText(cells[c], c, x, bottom_y, w, font, bold_row);

                x += w;
            }
            CurrentStream.Append("0 0 0 RG\n");
            _cursor_y = bottom_y;
        }

        // TƯ DUY: Nhận chuỗi, phông và độ rộng, trả về chuỗi vừa với ô.
        private static string ClipTextToWidth(string text, TrueTypeFontInfo font, float font_size, float max_width)
        {
            // Bước 1: Đo nội dung và cắt bớt nếu vượt chiều rộng cho phép.
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            if (font.MeasureWidth(text, font_size) <= max_width)
                return text;

            string ellipsis = "...";
            for (int length = text.Length - 1; length > 0; length--)
            {
                string candidate = text[..length] + ellipsis;
                if (font.MeasureWidth(candidate, font_size) <= max_width)
                    return candidate;
            }
            return ellipsis;
        }

        // TƯ DUY: Nhận tọa độ và chuỗi để ghi lệnh vẽ chữ vào PDF.
        private void EmitText(float x, float y, string text, float font_size, bool use_bold)
        {
            // Bước 1: Đổi chuỗi thành mã glyph phù hợp với phông.
            TrueTypeFontInfo font = use_bold ? _bold : _regular;
            string font_alias = use_bold ? "F2" : "F1";
            string hex_gids = font.EncodeTextAsHexGlyphIds(text);

            CurrentStream.AppendFormat(
                CultureInfo.InvariantCulture,
                "BT /{0} {1:0.##} Tf {2:0.##} {3:0.##} Td <{4}> Tj ET\n",
                font_alias, font_size, x, y, hex_gids);
        }

        // TƯ DUY: Trả về nội dung PDF hoàn chỉnh dưới dạng byte.
        public byte[] BuildPdfBytes()
        {
            // Bố trí số đối tượng PDF cố định để mọi tham chiếu chéo chính xác:
            // 1: Catalog, 2: Pages
            // 3..7: Regular Font (/F1) [Type0, CIDFont, FontDescriptor, FontFile2, ToUnicode]
            // 8..12: Bold Font (/F2) [Type0, CIDFont, FontDescriptor, FontFile2, ToUnicode]
            // Từ 13 trở đi: mỗi trang gồm [Page doi_tuong, Content luong doi_tuong]
            // Bước 1: Đăng ký các đối tượng phông và trang trước khi ghi bảng tra cứu.
            var objects = new Dictionary<int, byte[]>();

            AddFontObjects(objects, _regular, type0_id: 3, cid_id: 4, desc_id: 5, stream_id: 6, to_unicode_id: 7);
            AddFontObjects(objects, _bold, type0_id: 8, cid_id: 9, desc_id: 10, stream_id: 11, to_unicode_id: 12);

            List<int> page_ids = AddPageObjects(objects);
            int total_objects = 12 + 2 * page_ids.Count;

            string kids = string.Join(" ", page_ids.ConvertAll(id => $"{id} 0 R"));
            objects[1] = Encoding.ASCII.GetBytes("<< /Type /Catalog /Pages 2 0 R >>");
            objects[2] = Encoding.ASCII.GetBytes($"<< /Type /Pages /Count {page_ids.Count} /Kids [{kids}] >>");

            return WritePdfFile(objects, total_objects);
        }

        // TƯ DUY: Nhận phông và Ma các đối tượng cần thiết để gắn phông vào PDF.
        private static void AddFontObjects(
            Dictionary<int, byte[]> objects,
            TrueTypeFontInfo font,
            int type0_id,
            int cid_id,
            int desc_id,
            int stream_id,
            int to_unicode_id)
        {
            // Bước 1: Nén byte phông trước khi khai báo mô tả và bảng ký tự.
            byte[] compressed_font = CompressZlib(font.RawFontBytes);
            objects[stream_id] = BuildStreamObject(
                $"<< /Length {compressed_font.Length} /Length1 {font.RawFontBytes.Length} /Filter /FlateDecode >>",
                compressed_font);

            string base_font_name = font.PdfFontName;
            objects[desc_id] = Encoding.ASCII.GetBytes(
                $"<< /Type /FontDescriptor /FontName /{base_font_name} /Flags 32 " +
                $"/FontBBox [-500 -300 1200 1000] /ItalicAngle 0 " +
                $"/Ascent {font.Ascent} /Descent {font.Descent} /CapHeight {font.Ascent} /StemV 80 " +
                $"/FontFile2 {stream_id} 0 R >>");

            AddFontCharacterMaps(objects, font, base_font_name, type0_id, cid_id, desc_id, to_unicode_id);
        }

        // TƯ DUY: Nhận dữ liệu bảng và vẽ các dòng chi tiết ngang qua nhiều trang.
        private void DrawSectionRows(IReadOnlyList<ProjectStatisticsRow> rows, float[] col_widths,
            float row_height, string name_header, string count_header, string amount_header)
        {
            // Bước 1: Khi sang trang mới, lặp lại tiêu đề trước khi vẽ dòng.
            if (rows.Count == 0)
            {
                EnsureSpace(row_height);
                DrawTableRow(col_widths, ["-", "Không có dữ liệu trong kỳ lọc này", "0", "0"], row_height, bold_row: false, fill_gray: false);
            }
            else
            {
                for (int i = 0; i < rows.Count; i++)
                {
                    if (_cursor_y - row_height < _bottom_y)
                    {
                        AddNewPage();
                        DrawTableHeader(col_widths, ["STT", name_header, count_header, amount_header], row_height);
                    }

                    DrawSectionDataRow(rows[i], i + 1, col_widths, row_height);
                }
            }
        }

        // TƯ DUY: Nhận nội dung và vị trí ô, vẽ chữ theo cách căn của cột.
        private void DrawCellText(string o, int column, float left, float bottom, float width,
            TrueTypeFontInfo font, bool bold_row)
        {
            // Bước 1: Cắt nội dung nếu quá rộng và căn lề cho các cột số.
            string trimmed = ClipTextToWidth(o, font, 9f, width - 8f);
            float text_y = bottom + 6.5f;

            if (column >= 2)
            {
                float tw = font.MeasureWidth(trimmed, 9f);
                EmitText(left + width - 4f - tw, text_y, trimmed, 9f, bold_row);
            }
            else
            {
                EmitText(left + 4f, text_y, trimmed, 9f, bold_row);
            }
        }

        // TƯ DUY: Nhận bảng đối tượng PDF, thêm từng trang và trả về danh sách Ma trang.
        private List<int> AddPageObjects(Dictionary<int, byte[]> objects)
        {
            // Bước 1: Mỗi trang sử dụng một đối tượng mô tả và một luồng nội dung.
            var page_ids = new List<int>(_pages.Count);
            int next_id = 13;
            for (int i = 0; i < _pages.Count; i++)
            {
                int page_id = next_id++;
                int content_id = next_id++;
                page_ids.Add(page_id);

                DrawPageNumber(i);

                byte[] compressed_content = CompressZlib(Encoding.ASCII.GetBytes(_pages[i].ToString()));
                objects[content_id] = BuildStreamObject($"<< /Length {compressed_content.Length} /Filter /FlateDecode >>", compressed_content);

                objects[page_id] = Encoding.ASCII.GetBytes(
                    $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {_page_width.ToString(CultureInfo.InvariantCulture)} {_page_height.ToString(CultureInfo.InvariantCulture)}] " +
                    $"/Resources << /Font << /F1 3 0 R /F2 8 0 R >> >> /Contents {content_id} 0 R >>");
            }
            return page_ids;
        }

        // TƯ DUY: Nhận vị trí trang và vẽ số trang ở giữa chân trang.
        private void DrawPageNumber(int page_index)
        {
            // Bước 1: Đo chuỗi số trang để đặt nó vào chính giữa.
            // Thêm số trang ở chân trang
            string footer = $"Trang {page_index + 1}/{_pages.Count}";
            float fw = _regular.MeasureWidth(footer, 8.5f);
            _pages[page_index].AppendFormat(
                CultureInfo.InvariantCulture,
                "BT /F1 8.5 Tf {0:0.##} 24 Td <{1}> Tj ET\n",
                (_page_width - fw) / 2f,
                _regular.EncodeTextAsHexGlyphIds(footer));
        }

        // TƯ DUY: Nhận các đối tượng PDF và trả về nội dung hoàn chỉnh dưới dạng byte.
        private static byte[] WritePdfFile(Dictionary<int, byte[]> objects, int total_objects)
        {
            // Bước 1: Ghi phiên bản PDF, sau đó lưu vị trí byte của từng đối tượng.
            using var ms = new MemoryStream();
            WriteAscii(ms, "%PDF-1.4\n%\xE2\xE3\xCF\xD3\n");
            long[] offsets = new long[total_objects + 1];

            for (int id = 1; id <= total_objects; id++)
            {
                offsets[id] = ms.Position;
                WriteAscii(ms, $"{id} 0 obj\n");
                byte[] content = objects[id];
                ms.Write(content, 0, content.Length);
                WriteAscii(ms, "\nendobj\n");
            }

            // Bước 2: Đưa vị trí byte vào bảng tra cứu ở cuối file.
            WriteCrossReference(ms, total_objects, offsets);
            return ms.ToArray();
        }

        // TƯ DUY: Nhận vị trí của các đối tượng và ghi bảng tra cứu cùng phần kết thúc PDF.
        private static void WriteCrossReference(MemoryStream ms, int total_objects, long[] offsets)
        {
            // Bước 1: Ghi từng do_lech với độ rộng cố định để trình đọc tìm được đối tượng.
            long xref_offset = ms.Position;
            WriteAscii(ms, $"xref\n0 {total_objects + 1}\n");
            WriteAscii(ms, "0000000000 65535 f \n");
            for (int id = 1; id <= total_objects; id++)
                WriteAscii(ms, $"{offsets[id]:D10} 00000 n \n");

            WriteAscii(ms, $"trailer\n<< /Size {total_objects + 1} /Root 1 0 R >>\nstartxref\n{xref_offset}\n%%EOF\n");
        }

        // TƯ DUY: Nhận chuỗi lệnh PDF và ghi byte ASCII vào luồng kết quả.
        private static void WriteAscii(MemoryStream stream, string value)
        {
            // Bước 1: Dùng ASCII cho cú pháp PDF và ghi toàn bộ mảng byte.
            byte[] bytes = Encoding.ASCII.GetBytes(value);
            stream.Write(bytes, 0, bytes.Length);
        }

        // TƯ DUY: Nhận phông chữ và Ma đối tượng, tạo các bảng ký tự của phông.
        private static void AddFontCharacterMaps(Dictionary<int, byte[]> objects, TrueTypeFontInfo font,
            string base_font_name, int type0_id, int cid_id, int desc_id, int to_unicode_id)
        {
            // Bước 1: Gắn độ rộng, bảng Unicode và tham chiếu chéo để ký tự hiển thị đúng.
            string widths = font.BuildWidthsArray();
            objects[cid_id] = Encoding.ASCII.GetBytes(
                $"<< /Type /Font /Subtype /CIDFontType2 /BaseFont /{base_font_name} " +
                $"/CIDSystemInfo << /Registry (Adobe) /Ordering (Identity) /Supplement 0 >> " +
                $"/FontDescriptor {desc_id} 0 R /DW 600 /W [{widths}] /CIDToGIDMap /Identity >>");

            byte[] cmap_bytes = CompressZlib(Encoding.ASCII.GetBytes(font.BuildToUnicodeCMap()));
            objects[to_unicode_id] = BuildStreamObject($"<< /Length {cmap_bytes.Length} /Filter /FlateDecode >>", cmap_bytes);

            objects[type0_id] = Encoding.ASCII.GetBytes(
                $"<< /Type /Font /Subtype /Type0 /BaseFont /{base_font_name} " +
                $"/Encoding /Identity-H /DescendantFonts [{cid_id} 0 R] /ToUnicode {to_unicode_id} 0 R >>");
        }

        // TƯ DUY: Nhận mô tả và nội dung, trả về đối tượng luồng PDF.
        private static byte[] BuildStreamObject(string dict_header, byte[] payload)
        {
            // Bước 1: Ghi cú pháp bao quanh phần byte của luồng.
            using var ms = new MemoryStream();
            byte[] head = Encoding.ASCII.GetBytes(dict_header + "\nstream\n");
            byte[] bottom = Encoding.ASCII.GetBytes("\nendstream");
            ms.Write(head, 0, head.Length);
            ms.Write(payload, 0, payload.Length);
            ms.Write(bottom, 0, bottom.Length);
            return ms.ToArray();
        }

        // TƯ DUY: Nhận dữ liệu và trả về luồng đã nén Zlib.
        private static byte[] CompressZlib(byte[] data)
        {
            // Bước 1: Nén toàn bộ dữ liệu bằng kiểu nén khai báo trong PDF.
            using var result = new MemoryStream();
            using (var zlib = new ZLibStream(result, CompressionLevel.Optimal, leaveOpen: true))
                zlib.Write(data, 0, data.Length);
            return result.ToArray();
        }
    }

    // Đọc phông TrueType và cung cấp kích thước, mã ky_tu_glyph cho bộ vẽ PDF.
    private sealed class TrueTypeFontInfo
    {
        public required byte[] RawFontBytes { get; init; }
        public required string PdfFontName { get; init; }
        public required int UnitsPerEm { get; init; }
        public required int Ascent { get; init; }
        public required int Descent { get; init; }
        public required ushort[] AdvanceWidths { get; init; }
        public required Dictionary<char, ushort> CharToGlyph { get; init; }

        private readonly Dictionary<ushort, char> _used_glyph_unicode = new() { [0] = '\0' };

        // TƯ DUY: Nhận đường dẫn phông TrueType và trả về thông tin cần để vẽ chữ.
        public static TrueTypeFontInfo Load(string font_path)
        {
            // Bước 1: Đọc vị trí các bảng và kích thước ký tự từ tệp phông.
            byte[] data = File.ReadAllBytes(font_path);
            var tables = ReadTableOffsets(data);

            (int units_per_em, int ascent, int descent, int num_hmetrics) = ReadFontMetrics(data, tables);

            int maxp = tables["maxp"];
            int num_glyphs = ReadUInt16(data, maxp + 4);

            ushort[] advance_widths = ReadAdvanceWidths(data, tables["hmtx"], num_glyphs, num_hmetrics);

            Dictionary<char, ushort> char_to_glyph = ParseUnicodeCmap(data, tables["cmap"]);
            string safe_name = BuildFontName(font_path);

            return new TrueTypeFontInfo
            {
                RawFontBytes = data,
                PdfFontName = safe_name,
                UnitsPerEm = units_per_em,
                Ascent = ascent,
                Descent = descent,
                AdvanceWidths = advance_widths,
                CharToGlyph = char_to_glyph
            };
        }

        // TƯ DUY: Nhận chuỗi và cỡ chữ, trả về độ rộng khi vẽ.
        public float MeasureWidth(string text, float font_size)
        {
            // Bước 1: Cộng độ rộng của từng ky_tu_glyph ở cỡ chữ đã chọn.
            float total = 0f;
            foreach (char ch in text)
            {
                ushort gid = ResolveGlyph(ch);
                float unit_w = gid < AdvanceWidths.Length
                    ? AdvanceWidths[gid] * 1000f / UnitsPerEm
                    : 500f;
                total += unit_w * font_size / 1000f;
            }
            return total;
        }

        // TƯ DUY: Nhận chuỗi và trả về mã ky_tu_glyph dạng thập lục phân.
        public string EncodeTextAsHexGlyphIds(string text)
        {
            // Bước 1: Ghi các ky_tu_glyph đã dùng để hỗ trợ ánh xạ lại sang Unicode.
            var sb = new StringBuilder(text.Length * 4);
            foreach (char ch in text)
            {
                ushort gid = ResolveGlyph(ch);
                _used_glyph_unicode.TryAdd(gid, ch);
                sb.AppendFormat(CultureInfo.InvariantCulture, "{0:X4}", gid);
            }
            return sb.ToString();
        }

        // TƯ DUY: Trả về danh sách độ rộng của các ky_tu_glyph dùng trong PDF.
        public string BuildWidthsArray()
        {
            // Bước 1: Giữ thứ tự mã ky_tu_glyph để trình đọc tra đúng độ rộng.
            var sb = new StringBuilder();
            var sorted_gids = new List<ushort>(_used_glyph_unicode.Keys);
            sorted_gids.Sort();
            foreach (ushort gid in sorted_gids)
            {
                int w = gid < AdvanceWidths.Length
                    ? ScaleMetric(AdvanceWidths[gid], UnitsPerEm)
                    : 500;
                sb.AppendFormat(CultureInfo.InvariantCulture, "{0} [{1}] ", gid, w);
            }
            return sb.ToString();
        }

        // TƯ DUY: Trả về bảng quy đổi từ mã ky_tu_glyph sang ký tự Unicode.
        public string BuildToUnicodeCMap()
        {
            // Bước 1: Gom các ký tự đã xuất rồi chia thành khối ánh xạ.
            var pairs = new List<(ushort GlyphId, char Unicode)>();
            foreach (KeyValuePair<ushort, char> kvp in _used_glyph_unicode)
            {
                if (kvp.Key != 0 && kvp.Value != '\0')
                    pairs.Add((kvp.Key, kvp.Value));
            }
            pairs.Sort((a, b) => a.GlyphId.CompareTo(b.GlyphId));

            var sb = new StringBuilder();
            sb.AppendLine("/CIDInit /ProcSet findresource begin");
            sb.AppendLine("12 dict begin");
            sb.AppendLine("begincmap");
            sb.AppendLine("/CIDSystemInfo << /Registry (Adobe) /Ordering (UCS) /Supplement 0 >> def");
            sb.AppendLine("/CMapName /Adobe-Identity-UCS def");
            sb.AppendLine("/CMapType 2 def");
            sb.AppendLine("1 begincodespacerange");
            sb.AppendLine("<0000> <FFFF>");
            sb.AppendLine("endcodespacerange");

            WriteUnicodePairs(sb, pairs);

            sb.AppendLine("endcmap");
            sb.AppendLine("CMapName currentdict /CMap defineresource pop");
            sb.AppendLine("end");
            sb.AppendLine("end");
            return sb.ToString();
        }

        // TƯ DUY: Nhận ký tự và trả về mã ky_tu_glyph trong phông.
        private ushort ResolveGlyph(char ch)
        {
            // Bước 1: Tìm ký tự trong cmap và dùng giá trị dự phòng nếu thiếu.
            if (CharToGlyph.TryGetValue(ch, out ushort gid))
                return gid;
            if (CharToGlyph.TryGetValue('?', out ushort fallback))
                return fallback;
            return 0;
        }

        // TƯ DUY: Nhận dữ liệu phông, trả về vị trí các bảng theo tên.
        private static Dictionary<string, int> ReadTableOffsets(byte[] data)
        {
            // Bước 1: Đọc mục thư mục bảng theo đúng thứ tự trong tệp.
            int num_tables = ReadUInt16(data, 4);
            var map = new Dictionary<string, int>(num_tables, StringComparer.Ordinal);
            for (int i = 0; i < num_tables; i++)
            {
                int record_pos = 12 + i * 16;
                string tab_item = Encoding.ASCII.GetString(data, record_pos, 4);
                int offset = (int)ReadUInt32(data, record_pos + 8);
                map[tab_item] = offset;
            }
            return map;
        }

        // TƯ DUY: Nhận dữ liệu phông và vị trí cmap, trả về ánh xạ ký tự sang ky_tu_glyph.
        private static Dictionary<char, ushort> ParseUnicodeCmap(byte[] data, int cmap_offset)
        {
            // Bước 1: Chọn bảng Unicode rồi đọc các đoạn ánh xạ.
            int grid = FindUnicodeSubtable(data, cmap_offset);
            int seg_count = ReadUInt16(data, grid + 6) / 2;
            int end_code_pos = grid + 14;
            int start_code_pos = end_code_pos + (seg_count * 2) + 2;
            int id_delta_pos = start_code_pos + (seg_count * 2);
            int id_range_offset_pos = id_delta_pos + (seg_count * 2);

            var map = new Dictionary<char, ushort>();
            for (int segment = 0; segment < seg_count; segment++)
            {
                ushort end_code = ReadUInt16(data, end_code_pos + segment * 2);
                ushort start_code = ReadUInt16(data, start_code_pos + segment * 2);
                short id_delta = ReadInt16(data, id_delta_pos + segment * 2);
                ushort id_range_offset = ReadUInt16(data, id_range_offset_pos + segment * 2);

                if (start_code == 0xFFFF && end_code == 0xFFFF)
                    break;

                AddSegmentGlyphs(data, map, start_code, end_code, id_delta, id_range_offset,
                    id_range_offset_pos + segment * 2);
            }
            return map;
        }

        // TƯ DUY: Nhận bảng độ rộng phông và trả về độ rộng theo mã ky_tu_glyph.
        // TƯ DUY: Nhận các bảng phông, trả về đơn vị, chiều cao và số mục độ rộng.
        private static (int, int, int, int) ReadFontMetrics(byte[] data, Dictionary<string, int> tables)
        {
            // Bước 1: Đọc đơn vị và tỷ lệ của phông trước khi quy đổi chiều cao.
            int head = tables["head"];
            int units_per_em = ReadUInt16(data, head + 18);

            int hhea = tables["hhea"];
            int ascent = ScaleMetric(ReadInt16(data, hhea + 4), units_per_em);
            int descent = ScaleMetric(ReadInt16(data, hhea + 6), units_per_em);
            int num_hmetrics = ReadUInt16(data, hhea + 34);
            return (units_per_em, ascent, descent, num_hmetrics);
        }

        // TƯ DUY: Nhận bảng độ rộng phông và trả về độ rộng theo mã ky_tu_glyph.
        private static ushort[] ReadAdvanceWidths(byte[] data, int hmtx, int num_glyphs, int num_hmetrics)
        {
            // Bước 1: Dùng lại độ rộng cuối cho các ky_tu_glyph không có mục riêng.
            ushort[] advance_widths = new ushort[num_glyphs];
            ushort last_aw = 500;
            for (int g = 0; g < num_glyphs; g++)
            {
                if (g < num_hmetrics)
                {
                    last_aw = ReadUInt16(data, hmtx + g * 4);
                    advance_widths[g] = last_aw;
                }
                else
                {
                    advance_widths[g] = last_aw;
                }
            }
            return advance_widths;
        }

        // TƯ DUY: Nhận đường dẫn phông và trả về tên an toàn để ghi trong PDF.
        private static string BuildFontName(string font_path)
        {
            // Bước 1: Giữ ký tự chữ và số trong tên tep, thay ký tự khác bằng gạch dưới.
            string raw_name = Path.GetFileNameWithoutExtension(font_path);
            var safe_name = new StringBuilder("VietFont_");
            foreach (char ch in raw_name)
                safe_name.Append(char.IsLetterOrDigit(ch) ? ch : '_');
            return safe_name.ToString();
        }

        // TƯ DUY: Nhận bộ ghi và các cặp ky_tu_glyph, ghi khối ánh xạ ký tự Unicode.
        private static void WriteUnicodePairs(StringBuilder sb, List<(ushort GlyphId, char Unicode)> pairs)
        {
            // Bước 1: Chia mỗi khối tối đa 100 mục theo định dạng bảng ánh xạ PDF.
            // PDF quy định mỗi khối beginbfchar tối đa 100 mục.
            for (int start = 0; start < pairs.Count; start += 100)
            {
                int batch_count = Math.Min(100, pairs.Count - start);
                sb.AppendLine($"{batch_count} beginbfchar");
                for (int i = 0; i < batch_count; i++)
                {
                    (ushort gid, char ch) = pairs[start + i];
                    sb.AppendLine($"<{gid:X4}> <{(ushort)ch:X4}>");
                }
                sb.AppendLine("endbfchar");
            }
        }

        // TƯ DUY: Nhận dữ liệu phông và vị trí cmap, trả về vị trí bảng Unicode phù hợp.
        private static int FindUnicodeSubtable(byte[] data, int cmap_offset)
        {
            // Bước 1: Ưu tiên bảng Windows, nếu thiếu thì dùng bảng Unicode dự phòng.
            int num_subtables = ReadUInt16(data, cmap_offset + 2);
            int selected_format4_offset = -1;
            int fallback_format4_offset = -1;

            for (int i = 0; i < num_subtables; i++)
            {
                int pos = cmap_offset + 4 + i * 8;
                ushort platform_id = ReadUInt16(data, pos);
                ushort encoding_id = ReadUInt16(data, pos + 2);
                int subtable_offset = cmap_offset + (int)ReadUInt32(data, pos + 4);
                ushort format = ReadUInt16(data, subtable_offset);

                if (format == 4)
                {
                    if (platform_id == 3 && encoding_id == 1)
                        selected_format4_offset = subtable_offset;
                    else if (platform_id == 0 && fallback_format4_offset < 0)
                        fallback_format4_offset = subtable_offset;
                }
            }

            int grid = selected_format4_offset >= 0 ? selected_format4_offset : fallback_format4_offset;
            if (grid < 0)
                throw new InvalidOperationException("Font TrueType không có bảng cmap Format 4 Unicode.");
            return grid;
        }

        // TƯ DUY: Nhận một đoạn cmap và điền các mã ky_tu_glyph tìm được vào ánh xạ ký tự.
        private static void AddSegmentGlyphs(byte[] data, Dictionary<char, ushort> map,
            int start_code, int end_code, short id_delta, ushort id_range_offset, int range_slot)
        {
            // Bước 1: Dùng độ lệch trực tiếp hoặc đọc ky_tu_glyph từ bảng theo loại đoạn.
            for (int id = start_code; id <= end_code; id++)
            {
                ushort glyph_id;
                if (id_range_offset == 0)
                {
                    glyph_id = unchecked((ushort)(id + id_delta));
                }
                else
                {
                    int range_slot_address = range_slot;
                    int glyph_addr = range_slot_address + id_range_offset + (id - start_code) * 2;
                    ushort raw_gid = ReadUInt16(data, glyph_addr);
                    glyph_id = raw_gid == 0 ? (ushort)0 : unchecked((ushort)(raw_gid + id_delta));
                }

                if (glyph_id != 0)
                    map[(char)id] = glyph_id;
            }
        }

        // TƯ DUY: Nhận chỉ số phông và số đơn vị em, trả về giá trị được quy đổi.
        private static int ScaleMetric(int value, int units_per_em)
        {
            // Bước 1: Quy về thang đo 1000 đơn vị dùng trong PDF.
            return (int)Math.Round(value * 1000.0 / units_per_em);
        }

        // TƯ DUY: Nhận dữ liệu và do_lech, trả về số 16 bit không dấu.
        private static ushort ReadUInt16(byte[] data, int pos)
        {
            // Bước 1: Đọc theo thứ tự byte của TrueType.
            return (ushort)((data[pos] << 8) | data[pos + 1]);
        }

        // TƯ DUY: Nhận dữ liệu và do_lech, trả về số 16 bit có dấu.
        private static short ReadInt16(byte[] data, int pos)
        {
            // Bước 1: Diễn giải dấu theo cách biểu diễn của TrueType.
            return unchecked((short)((data[pos] << 8) | data[pos + 1]));
        }

        // TƯ DUY: Nhận dữ liệu và do_lech, trả về số 32 bit không dấu.
        private static uint ReadUInt32(byte[] data, int pos)
        {
            // Bước 1: Ghép bốn byte theo thứ tự của TrueType.
            return ((uint)data[pos] << 24) | ((uint)data[pos + 1] << 16) | ((uint)data[pos + 2] << 8) | data[pos + 3];
        }
    }
}
