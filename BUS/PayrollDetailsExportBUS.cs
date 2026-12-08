using System.Globalization;
using System.IO.Compression;
using System.Xml.Linq;
using DAO;

namespace BUS;

// Xuất nội dung đã nạp trong cửa sổ; không đọc lại hoặc tính lại dữ liệu lương.
public sealed class PayrollDetailsExportBUS
{
    private static readonly CultureInfo culture = CultureInfo.GetCultureInfo("vi-VN");
    private static readonly XNamespace worksheet = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace relation = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private sealed record ExcelRow(object?[] Cells, int Type = 0, bool MergeCell = false);

    public void ExportPdf(string path, PayrollDetailsReport report)
    {
        Check(path, report);
        new ProjectPdfReportBUS().ExportPayrollDetailsToPdf(path, report);
    }

    public void ExportExcel(string path, PayrollDetailsReport report)
    {
        Check(path, report);
        var payroll_record = report.Payroll;
        var annual=report.AnnualSummary;
        var overview = annual is null ? new List<ExcelRow>
        {
            new(["BẢNG LƯƠNG CHI TIẾT"], 4, true), new([]),
            new(["Nhân viên", payroll_record.EmployeeName]), new(["Mã nhân viên", payroll_record.EmployeeId]),
            new(["Mã bảng lương", payroll_record.Id]), new(["Kỳ lương", $"{payroll_record.SalaryMonth:00}/{payroll_record.SalaryYear} - Quý {payroll_record.SalaryQuarter}"]),
            new(["Chấm công tháng", payroll_record.MonthlyAttendanceId]), new(["Ngày công", payroll_record.WorkDays]),
            new(["Lương cơ bản (đ)", payroll_record.BaseSalary]), new(["Trạng thái", payroll_record.Status]),
            new([report.SourceNote], 5, true), new([]),
            new(["KHOẢN LƯƠNG", "NỘI DUNG / LÝ DO", "SỐ TIỀN (đ)"], 1)
        } : new List<ExcelRow>
        {
            new(["BẢNG LƯƠNG "+annual.PeriodLabel.ToUpperInvariant()],4,true),new([]),
            new(["Nhân viên",annual.EmployeeName]),new(["Mã nhân viên",annual.EmployeeId]),
            new(["Kỳ lương",annual.PeriodLabel]),new(["Số tháng đã có lương",annual.MonthCount]),new(["Tổng ngày công",annual.WorkDays]),
            new([report.SourceNote],5,true),new([]),new([$"KHOẢN LƯƠNG {annual.PeriodUnit.ToUpperInvariant()}","NỘI DUNG","SỐ TIỀN (đ)"],1)
        };
        foreach (var component in report.Components)
        {
            // Mỗi dòng giải thích có một hàng riêng để nhiều dự án không bị cắt mất.
            string[] rows = component.Content.Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < rows.Length; i++)
                overview.Add(new([i == 0 ? component.ComponentName : "", rows[i], i == 0 ? component.Amount : null], component.IsTotal ? 6 : 0));
            overview.Add(new([]));
        }

        var source = new List<ExcelRow> { new([annual is null?"CHỨNG TỪ NGUỒN BẢNG LƯƠNG " + payroll_record.Id:"BẢNG LƯƠNG CÁC THÁNG "+annual.PeriodLabel.ToUpperInvariant()], 4, true) };
        foreach (var component in report.Sources)
        {
            source.Add(new([]));
            source.Add(new([component.Title], 1, true));
            source.Add(new(["Số đã lưu (" + component.Unit + ")", component.SavedAmount]));
            if (component.SourceTotal is decimal total) source.Add(new(["Tổng chi tiết (" + component.Unit + ")", total]));
            source.Add(new([component.Explanation], 0, true));
            source.Add(new([component.SourceNote], 5, true));
            source.Add(new(component.Columns.Cast<object?>().ToArray(), 1));
            foreach (var row in component.Rows) source.Add(new(row));
            if (component.PeriodNotice.Length > 0) source.Add(new([component.PeriodNotice], 0, true));
            else if (component.Rows.Count == 0) source.Add(new(["Chưa có chi tiết nguồn trong kỳ lương đang xem."], 0, true));
        }

        using var memory = new MemoryStream();
        using (var package = new ZipArchive(memory, ZipArchiveMode.Create, true))
        {
            Write(package, "[Content_Types].xml", XDocument.Parse("""
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
                  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
                  <Default Extension="xml" ContentType="application/xml"/>
                  <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
                  <Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>
                  <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
                  <Override PartName="/xl/worksheets/sheet2.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
                </Types>
                """));
            Write(package, "_rels/.rels", Relations(("rId1", "officeDocument", "xl/workbook.xml")));
            Write(package, "xl/_rels/workbook.xml.rels", Relations(("rId1", "worksheet", "worksheets/sheet1.xml"),
                ("rId2", "worksheet", "worksheets/sheet2.xml"), ("rId3", "styles", "styles.xml")));
            Write(package, "xl/workbook.xml", new XDocument(new XElement(worksheet + "workbook",
                new XAttribute(XNamespace.Xmlns + "r", relation),
                new XElement(worksheet + "sheets", new[] { "TongQuan", "ChungTuNguon" }.Select((name, i) =>
                    new XElement(worksheet + "sheet", new XAttribute("name", name), new XAttribute("sheetId", i + 1), new XAttribute(relation + "id", "rId" + (i + 1))))))));
            Write(package, "xl/styles.xml", CreateStyle());
            Write(package, "xl/worksheets/sheet1.xml", CreatePage(overview, [30, 95, 24]));
            Write(package, "xl/worksheets/sheet2.xml", CreatePage(source, [26, 30, 36, 28, 48, 26, 48, 60, 24]));
        }
        File.WriteAllBytes(path, memory.ToArray());
    }

    private static void Check(string path, PayrollDetailsReport report)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Chọn đường dẫn xuất bảng lương.");
        ArgumentNullException.ThrowIfNull(report);
        if (report.Components.Count == 0) throw new ArgumentException("Chưa có nội dung bảng lương để xuất.");
    }

    private static void Write(ZipArchive package, string name, XDocument xml)
    {
        using var file = package.CreateEntry(name).Open();
        xml.Save(file);
    }

    private static XDocument Relations(params (string Id, string Type, string Move)[] relations)
    {
        XNamespace layout_space = "http://schemas.openxmlformats.org/package/2006/relationships";
        return new(new XElement(layout_space + "Relationships", relations.Select(q => new XElement(layout_space + "Relationship",
            new XAttribute("Id", q.Id), new XAttribute("Type", relation.NamespaceName + "/" + q.Type), new XAttribute("Target", q.Move)))));
    }

    private static XDocument CreatePage(List<ExcelRow> rows, double[] width)
    {
        if (rows.Count > 1048576) throw new ArgumentException("Quá giới hạn dòng của Excel.");
        var data = new XElement(worksheet + "sheetData");
        var join_mode = new List<XElement>();
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var row_item = new XElement(worksheet + "row", new XAttribute("r", i + 1));
            double height = 20;
            for (int column = 0; column < row.Cells.Length; column++)
            {
                object? value = row.Cells[column];
                if (value is null) continue;
                string address = (char)('A' + column) + (i + 1).ToString(CultureInfo.InvariantCulture);
                bool is_number = value is decimal or int or double or long;
                int type_value = is_number ? row.Type == 6 ? 3 : row.Type == 0 ? 2 : row.Type : row.Type;
                var o = new XElement(worksheet + "c", new XAttribute("r", address), new XAttribute("s", type_value));
                string text_value = value is DateTime date ? date.ToString("dd/MM/yyyy", culture)
                    : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
                if (is_number) o.Add(new XElement(worksheet + "v", text_value));
                else
                {
                    if (text_value.Length > 32767) throw new ArgumentException("Nội dung chứng từ vượt giới hạn của một ô Excel.");
                    o.Add(new XAttribute("t", "inlineStr"), new XElement(worksheet + "is", new XElement(worksheet + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), text_value)));
                }
                row_item.Add(o);
                double empty = row.MergeCell ? width.Sum() : width[column];
                double row_count = text_value.Replace("\r\n", "\n").Split('\n').Sum(c => Math.Max(1, Math.Ceiling(c.Length / Math.Max(1, empty * 0.8))));
                height = Math.Max(height, row_count * 16 + 6);
            }
            if (row.Type == 4) height = Math.Max(height, 32);
            row_item.Add(new XAttribute("ht", Math.Min(409, height)), new XAttribute("customHeight", 1));
            data.Add(row_item);
            if (row.MergeCell) join_mode.Add(new XElement(worksheet + "mergeCell", new XAttribute("ref", $"A{i + 1}:{(char)('A' + width.Length - 1)}{i + 1}")));
        }
        var page = new XElement(worksheet + "worksheet",
            new XElement(worksheet + "sheetViews", new XElement(worksheet + "sheetView", new XAttribute("workbookViewId", 0), new XAttribute("showGridLines", 0))),
            new XElement(worksheet + "cols", width.Select((empty, i) => new XElement(worksheet + "col", new XAttribute("min", i + 1), new XAttribute("max", i + 1), new XAttribute("width", empty), new XAttribute("customWidth", 1)))), data);
        if (join_mode.Count > 0) page.Add(new XElement(worksheet + "mergeCells", new XAttribute("count", join_mode.Count), join_mode));
        page.Add(new XElement(worksheet + "pageMargins", new XAttribute("left", 0.25), new XAttribute("right", 0.25),
            new XAttribute("top", 0.4), new XAttribute("bottom", 0.4), new XAttribute("header", 0.2), new XAttribute("footer", 0.2)));
        return new(page);
    }

    private static XDocument CreateStyle() => XDocument.Parse("""
        <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
          <numFmts count="1"><numFmt numFmtId="164" formatCode="#,##0.##"/></numFmts>
          <fonts count="3"><font><sz val="11"/><name val="Calibri"/></font><font><b/><sz val="11"/><name val="Calibri"/></font><font><b/><sz val="16"/><color rgb="FFFFFFFF"/><name val="Calibri"/></font></fonts>
          <fills count="6"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill><fill><patternFill patternType="solid"><fgColor rgb="FF2C445C"/></patternFill></fill><fill><patternFill patternType="solid"><fgColor rgb="FFE9EFF4"/></patternFill></fill><fill><patternFill patternType="solid"><fgColor rgb="FFE2F2EB"/></patternFill></fill><fill><patternFill patternType="solid"><fgColor rgb="FFFFF8E5"/></patternFill></fill></fills>
          <borders count="1"><border><left/><right/><top/><bottom/><diagonal/></border></borders>
          <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
          <cellXfs count="7">
            <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0" applyAlignment="1"><alignment vertical="top" wrapText="1"/></xf>
            <xf numFmtId="0" fontId="1" fillId="3" borderId="0" xfId="0" applyAlignment="1"><alignment vertical="top" wrapText="1"/></xf>
            <xf numFmtId="164" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1" applyAlignment="1"><alignment horizontal="right" vertical="top" wrapText="1"/></xf>
            <xf numFmtId="164" fontId="1" fillId="4" borderId="0" xfId="0" applyNumberFormat="1" applyAlignment="1"><alignment horizontal="right" vertical="top" wrapText="1"/></xf>
            <xf numFmtId="0" fontId="2" fillId="2" borderId="0" xfId="0" applyAlignment="1"><alignment vertical="center" wrapText="1"/></xf>
            <xf numFmtId="0" fontId="0" fillId="5" borderId="0" xfId="0" applyAlignment="1"><alignment vertical="top" wrapText="1"/></xf>
            <xf numFmtId="0" fontId="1" fillId="4" borderId="0" xfId="0" applyAlignment="1"><alignment vertical="top" wrapText="1"/></xf>
          </cellXfs>
          <cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles>
        </styleSheet>
        """);
}
