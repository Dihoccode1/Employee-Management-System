using System.Globalization;
using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;

namespace BUS;

// Xuất danh sách đang xem thành XLSX, không truy vấn hoặc sửa database.
public sealed class RecordListExcelBUS
{
    private const string Spreadsheet = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    // Giữ định dạng cũ cho các cửa sổ đang dùng XLS.
    public void ExportXls(string file_path, string title, string subtitle, IReadOnlyList<string> columns,
        IReadOnlyList<object?[]> records)
    {
        if (string.IsNullOrWhiteSpace(file_path)) throw new ArgumentException("Hãy chọn đường dẫn lưu Excel.");
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(records);
        if (columns.Count is < 1 or > 256 || records.Count > 65532)
            throw new ArgumentException("Danh sách vượt giới hạn dòng hoặc cột của tệp XLS.");
        if (records.Any(row => row.Length != columns.Count)) throw new ArgumentException("Số cột dữ liệu không khớp với tiêu đề.");
        var rows = new List<IReadOnlyList<object?>>
        {
            new object?[] { title }, new object?[] { subtitle },
            new object?[] { "Số bản ghi", records.Count }, columns.Cast<object?>().ToArray()
        };
        rows.AddRange(records);
        XlsWorkbookCodec.WriteXls(file_path, "DanhSach", rows);
    }

    public void ExportXlsx(string file_path, string title, string subtitle, IReadOnlyList<string> columns,
        IReadOnlyList<object?[]> records)
    {
        if (string.IsNullOrWhiteSpace(file_path)) throw new ArgumentException("Hãy chọn đường dẫn lưu Excel.");
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(records);
        if (columns.Count is < 1 or > 16384 || records.Count > 1048572)
            throw new ArgumentException("Danh sách vượt giới hạn dòng hoặc cột của tệp Excel.");
        if (records.Any(row => row.Length != columns.Count))
            throw new ArgumentException("Số cột dữ liệu không khớp với tiêu đề.");
        using var memory = new MemoryStream();
        using (var package = new ZipArchive(memory, ZipArchiveMode.Create, true))
        {
            void Part(string name, string xml)
            {
                using var stream = package.CreateEntry(name).Open();
                XDocument.Parse(xml).Save(stream);
            }
            Part("[Content_Types].xml", """
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
                  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
                  <Default Extension="xml" ContentType="application/xml"/>
                  <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
                  <Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>
                  <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
                </Types>
                """);
            Part("_rels/.rels", """
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
                </Relationships>
                """);
            Part("xl/_rels/workbook.xml.rels", """
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
                  <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>
                </Relationships>
                """);
            Part("xl/workbook.xml", """
                <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
                  <sheets><sheet name="DanhSach" sheetId="1" r:id="rId1"/></sheets>
                </workbook>
                """);
            Part("xl/styles.xml", """
                <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
                  <numFmts count="1"><numFmt numFmtId="164" formatCode="#,##0.##"/></numFmts>
                  <fonts count="3"><font><sz val="11"/><name val="Calibri"/></font><font><b/><color rgb="FFFFFFFF"/><sz val="11"/><name val="Calibri"/></font><font><b/><sz val="15"/><name val="Calibri"/></font></fonts>
                  <fills count="3"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill><fill><patternFill patternType="solid"><fgColor rgb="FF2C5577"/><bgColor indexed="64"/></patternFill></fill></fills>
                  <borders count="1"><border><left/><right/><top/><bottom/><diagonal/></border></borders>
                  <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
                  <cellXfs count="4">
                    <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0" applyAlignment="1"><alignment vertical="top" wrapText="1"/></xf>
                    <xf numFmtId="0" fontId="1" fillId="2" borderId="0" xfId="0" applyFont="1" applyFill="1" applyAlignment="1"><alignment vertical="center" wrapText="1"/></xf>
                    <xf numFmtId="0" fontId="2" fillId="0" borderId="0" xfId="0" applyFont="1"/>
                    <xf numFmtId="164" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1" applyAlignment="1"><alignment vertical="top"/></xf>
                  </cellXfs>
                  <cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles>
                </styleSheet>
                """);
            WriteSheet(package, title, subtitle, columns, records);
        }
        File.WriteAllBytes(file_path, memory.ToArray());
    }

    private static string ColumnName(int index)
    {
        string name = "";
        for (index++; index > 0; index = (index - 1) / 26) name = (char)('A' + (index - 1) % 26) + name;
        return name;
    }

    private static void WriteSheet(ZipArchive package, string title, string subtitle, IReadOnlyList<string> columns, IReadOnlyList<object?[]> records)
    {
        using var stream = package.CreateEntry("xl/worksheets/sheet1.xml").Open();
        using var writer = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new System.Text.UTF8Encoding(false) });
        XNamespace ns = Spreadsheet;
        writer.WriteStartDocument(); writer.WriteStartElement("worksheet", Spreadsheet);
        new XElement(ns + "sheetViews", new XElement(ns + "sheetView", new XAttribute("workbookViewId", "0"),
            new XElement(ns + "pane", new XAttribute("ySplit", "4"), new XAttribute("topLeftCell", "A5"),
                new XAttribute("activePane", "bottomLeft"), new XAttribute("state", "frozen")))).WriteTo(writer);
        var widths = columns.Select((column, index) => Math.Clamp(Math.Max(column.Length,
            records.Take(150).Select(row => Convert.ToString(row[index], CultureInfo.InvariantCulture)?.Length ?? 0).DefaultIfEmpty().Max()) + 3, 15, 60)).ToArray();
        new XElement(ns + "cols", widths.Select((width, index) => new XElement(ns + "col", new XAttribute("min", index + 1),
            new XAttribute("max", index + 1), new XAttribute("width", width), new XAttribute("customWidth", "1")))).WriteTo(writer);
        writer.WriteStartElement("sheetData", Spreadsheet);
        void Row(int number, IReadOnlyList<object?> values, int style = 0)
        {
            var row = new XElement(ns + "row", new XAttribute("r", number));
            double height = style == 2 ? 30 : 24;
            for (int index = 0; index < values.Count; index++)
            {
                object? value = values[index];
                if (value is null or DBNull) continue;
                bool numeric = value is byte or short or int or long or float or double or decimal;
                string text = value is DateTime date ? date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
                    : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
                if (text.Length > 32767) throw new ArgumentException("Nội dung một ô vượt giới hạn 32.767 ký tự của Excel.");
                var cell = new XElement(ns + "c", new XAttribute("r", ColumnName(index) + number), new XAttribute("s", numeric && style == 0 ? 3 : style));
                if (numeric) cell.Add(new XElement(ns + "v", text));
                else cell.Add(new XAttribute("t", "inlineStr"), new XElement(ns + "is", new XElement(ns + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), text)));
                row.Add(cell);
                if (number >= 4) height = Math.Max(height, Math.Min(180, text.Split('\n').Sum(line => Math.Max(1, Math.Ceiling(line.Length / (double)widths[index]))) * 15 + 6));
            }
            row.Add(new XAttribute("ht", height), new XAttribute("customHeight", "1")); row.WriteTo(writer);
        }
        Row(1, new object?[] { title }, 2); Row(2, new object?[] { subtitle });
        Row(3, columns.Count == 1 ? new object?[] { $"Số bản ghi: {records.Count}" } : new object?[] { "Số bản ghi", records.Count });
        Row(4, columns.Cast<object?>().ToArray(), 1);
        for (int index = 0; index < records.Count; index++) Row(index + 5, records[index]);
        writer.WriteEndElement();
        new XElement(ns + "autoFilter", new XAttribute("ref", $"A4:{ColumnName(columns.Count - 1)}{records.Count + 4}")).WriteTo(writer);
        if (columns.Count > 1) new XElement(ns + "mergeCells", new XAttribute("count", "2"),
            new XElement(ns + "mergeCell", new XAttribute("ref", $"A1:{ColumnName(columns.Count - 1)}1")),
            new XElement(ns + "mergeCell", new XAttribute("ref", $"A2:{ColumnName(columns.Count - 1)}2"))).WriteTo(writer);
        writer.WriteEndElement(); writer.WriteEndDocument();
    }
}
