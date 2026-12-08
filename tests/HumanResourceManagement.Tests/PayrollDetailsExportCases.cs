using System.Globalization;
using System.IO.Compression;
using System.Xml.Linq;
using BUS;
using DAO;

namespace HumanResourceManagement.Tests;

internal static class PayrollDetailsExportCases
{
    public static async Task RunAsync()
    {
        var export = new PayrollDetailsExportBUS();
        string reason = "Nội dung dài có dấu tiếng Việt & ký hiệu < >: " + new string('ộ', 600);
        var report = new PayrollDetailsReport
        {
            Payroll = new() { Id = "BLTEST", EmployeeId = "NVTEST", EmployeeName = "Nguyễn Hải", SalaryMonth = 9, SalaryYear = 2026 },
            SourceNote = "Đối chiếu chứng từ hiện tại.",
            Sources = [new() { Property = "ProjectBonus", Title = "Thưởng dự án", SavedAmount = 1234.56m,
                Columns = ["Mã thưởng", "Mã dự án", "Lý do", "Số tiền (đ)"], Rows = [["KT1", "DA1", reason, 1234.56m]] },
                new() { Property = nameof(Payroll.ProjectAllowance), Title = "Phụ cấp dự án", SavedAmount = 0,
                    PeriodNotice = "Tháng 09/2026 không phát sinh phụ cấp dự án trong bảng lương này.", Columns = ["Mã", "Số tiền (đ)"] }]
        };
        report.Components.Add(new("Thưởng dự án", $"Dự án DA1{Environment.NewLine}Dự án DA2{Environment.NewLine}{reason}", 1234.56m));
        report.Components.Add(new("Tiền phạt", "BB001: Đi trễ", 100.25m));
        report.Components.Add(new("LƯƠNG THỰC NHẬN", "Thưởng trừ tiền phạt", 1134.31m, true));
        string file = Path.Combine(Path.GetTempPath(), "ChiTietLuong_" + Guid.NewGuid().ToString("N") + ".xlsx");
        try
        {
            export.ExportExcel(file, report);
            using var package = ZipFile.OpenRead(file);
            XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            XDocument Read(string name) { using var stream = package.GetEntry(name)!.Open(); return XDocument.Load(stream); }
            var workbook = Read("xl/workbook.xml");
            Program.Assert(workbook.Descendants(ns + "sheet").Select(s => (string?)s.Attribute("name")).SequenceEqual(["TongQuan", "ChungTuNguon"]), "Excel có hai trang tổng quan và chứng từ nguồn.");
            var total = Read("xl/worksheets/sheet1.xml");
            var source = Read("xl/worksheets/sheet2.xml");
            string all_items = string.Join("\n", total.Descendants(ns + "t").Select(t => t.Value));
            Program.Assert(all_items.Contains("DA1") && all_items.Contains("DA2") && all_items.Contains(reason)
                && source.Descendants(ns + "t").Any(t => t.Value == reason), "Giữ đủ nhiều dự án, Unicode, ký hiệu XML và lý do dài hơn 255 ký tự.");
            var numbers = total.Descendants(ns + "c").Where(c => c.Element(ns + "v") is not null)
                .Select(c => decimal.Parse(c.Element(ns + "v")!.Value, CultureInfo.InvariantCulture)).ToList();
            Program.Assert(numbers.Contains(1234.56m) && numbers.Contains(100.25m) && numbers.Contains(1134.31m), "Tiền Excel là số thật, giữ đủ hai chữ số lẻ.");
            Program.Assert(!total.Descendants(ns + "f").Any(), "Nội dung xuất là dữ liệu đã lưu, không tạo công thức từ văn bản người nhập.");
            Program.Assert(source.Descendants(ns + "t").Any(item => item.Value == report.Sources[1].PeriodNotice),
                "Excel giữ thông báo không phát sinh theo đúng loại khoản và tháng lương.");
        }
        finally { if (File.Exists(file)) File.Delete(file); }
        await Program.Reject<ArgumentException>(() => { export.ExportExcel("", report); return Task.CompletedTask; });
    }
}
