using System.IO.Compression;
using System.Xml.Linq;
using BUS;

namespace HumanResourceManagement.Tests;

internal static class RecordListExcelCases
{
    public static async Task RunAsync()
    {
        string path = Path.Combine(Path.GetTempPath(), "SearchResults_" + Guid.NewGuid().ToString("N") + ".xlsx");
        string note = string.Concat(Enumerable.Repeat("Phân công dự án, lý do phạt và chứng từ đầy đủ. ", 40));
        var service = new RecordListExcelBUS();
        try
        {
            service.ExportXlsx(path, "Kết quả tìm kiếm", "Phòng ban PB001", ["Mã", "Tiền", "Ngày", "Nội dung", "Điện thoại", "Ghi chú", "Trống"],
                [new object?[] { "NV001", 1234567.75m, new DateTime(2026, 12, 4), note, "0900123456", "=SUM(1,2)", null }]);
            using (var zip = ZipFile.OpenRead(path))
            {
                using var stream = zip.GetEntry("xl/worksheets/sheet1.xml")!.Open();
                var xml = XDocument.Load(stream); XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
                var cells = xml.Descendants(ns + "c").ToDictionary(c => (string)c.Attribute("r")!);
                string Text(string address) => string.Concat(cells[address].Descendants(ns + "t").Select(t => t.Value));
                Program.Assert(Text("A5") == "NV001" && Text("D5") == note && Text("E5") == "0900123456",
                    "Xuất đúng mã, giữ toàn bộ ghi chú dài và số điện thoại có số 0 đầu.");
                Program.Assert(cells["B5"].Element(ns + "v")!.Value == "1234567.75" && Text("C5") == "04/12/2026",
                    "Số tiền là ô số để tính tổng; ngày giữ định dạng dễ đọc.");
                Program.Assert(Text("F5") == "=SUM(1,2)" && !xml.Descendants(ns + "f").Any() && !cells.ContainsKey("G5"),
                    "Nội dung bắt đầu bằng dấu bằng được giữ là chữ, ô thiếu dữ liệu để trống.");
                Program.Assert(xml.Descendants(ns + "row").Count() == 5 && Text("A2") == "Phòng ban PB001",
                    "Chỉ xuất các dòng được truyền sau lọc, kèm phạm vi danh sách.");
            }
            service.ExportXlsx(path, "Kết quả rỗng", "Không có bản ghi khớp", ["Mã"], []);
            using (var zip = ZipFile.OpenRead(path))
            {
                using var stream = zip.GetEntry("xl/worksheets/sheet1.xml")!.Open();
                XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
                Program.Assert(XDocument.Load(stream).Descendants(ns + "row").Count() == 4, "Kết quả rỗng vẫn xuất được tiêu đề và tên cột.");
            }
            await Program.Reject<ArgumentException>(() => { service.ExportXlsx(path, "Sai cột", "", ["Mã"], [new object?[] { "NV001", "Dư cột" }]); return Task.CompletedTask; });
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }
}
