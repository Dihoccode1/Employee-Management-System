using System.Text;
using System.Text.RegularExpressions;
using BUS;
using DAO;

namespace HumanResourceManagement.Tests;

internal static class RecordDetailsPdfCases
{
    public static async Task RunAsync()
    {
        var report = new RecordDetailsReport
        {
            RecordId = "NV005", Title = "CHI TIẾT HỒ SƠ NHÂN VIÊN", Subtitle = "NV005 - Nguyễn Minh Châu"
        };
        var personal = new RecordDetailsSection { Title = "THÔNG TIN CÁ NHÂN" };
        personal.Fields.Add(new("Mã nhân viên", "NV005"));
        personal.Fields.Add(new("Họ và tên", "Nguyễn Minh Châu"));
        personal.Fields.Add(new("Ngày sinh", "25/02/1997"));
        report.Sections.Add(personal);
        var long_section = new RecordDetailsSection { Title = "NỘI DUNG DÀI" };
        long_section.Fields.Add(new("Mô tả", string.Concat(Enumerable.Repeat("Thông tin dự án, phụ cấp và bàn giao đầy đủ có dấu tiếng Việt. ", 180))
            + new string('ộ', 300) + " END_OF_DETAILS"));
        report.Sections.Add(long_section);
        string directory = Path.Combine(AppContext.BaseDirectory, "RecordDetailsPdfChecks");
        Directory.CreateDirectory(directory);
        string file = Path.Combine(directory, "unicode-long-details.pdf");
        var exporter = new RecordDetailsPdfBUS();
        exporter.ExportPdf(file, report);
        byte[] bytes = File.ReadAllBytes(file);
        string pdf = Encoding.Latin1.GetString(bytes);
        Program.Assert(pdf.StartsWith("%PDF-1.4") && pdf.TrimEnd().EndsWith("%%EOF"), "Tệp xuất có header và kết thúc PDF hợp lệ.");
        Program.Assert(pdf.Contains("/ToUnicode") && pdf.Contains("/FontFile2"), "Nhúng font và ánh xạ Unicode cho chữ tiếng Việt.");
        Program.Assert(Regex.Matches(pdf, @"/Type /Page\b").Count > 1, "Nội dung dài được chia nhiều trang.");
        await Program.Reject<ArgumentException>(() => { exporter.ExportPdf("", report); return Task.CompletedTask; });
        await Program.Reject<ArgumentException>(() => { exporter.ExportPdf(file, new RecordDetailsReport()); return Task.CompletedTask; });
        await Program.Reject<ArgumentNullException>(() => { exporter.ExportPdf(file, null!); return Task.CompletedTask; });
    }
}
