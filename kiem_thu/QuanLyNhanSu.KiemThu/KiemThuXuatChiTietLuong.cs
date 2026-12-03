using System.Globalization;
using System.IO.Compression;
using System.Xml.Linq;
using BUS;
using DAO;

namespace QuanLyNhanSu.KiemThu;

internal static class KiemThuXuatChiTietLuong
{
    public static async Task ThucHienAsync()
    {
        var xuat = new XuatChiTietBangLuongBUS();
        string ly_do = "Nội dung dài có dấu tiếng Việt & ký hiệu < >: " + new string('ộ', 600);
        var bao_cao = new BaoCaoChiTietBangLuong
        {
            BangLuong = new() { Ma = "BLTEST", MaNhanVien = "NVTEST", TenNhanVien = "Nguyễn Hải", ThangLuong = 9, NamLuong = 2026 },
            GhiChuNguon = "Đối chiếu chứng từ hiện tại.",
            CacNguon = [new() { ThuocTinh = "ThuongDuAn", TieuDe = "Thưởng dự án", SoDaLuu = 1234.56m,
                CacCot = ["Mã thưởng", "Mã dự án", "Lý do", "Số tiền (đ)"], CacDong = [["KT1", "DA1", ly_do, 1234.56m]] }]
        };
        bao_cao.CacKhoan.Add(new("Thưởng dự án", $"Dự án DA1{Environment.NewLine}Dự án DA2{Environment.NewLine}{ly_do}", 1234.56m));
        bao_cao.CacKhoan.Add(new("Tiền phạt", "BB001: Đi trễ", 100.25m));
        bao_cao.CacKhoan.Add(new("LƯƠNG THỰC NHẬN", "Thưởng trừ tiền phạt", 1134.31m, true));
        string tep = Path.Combine(Path.GetTempPath(), "ChiTietLuong_" + Guid.NewGuid().ToString("N") + ".xlsx");
        try
        {
            xuat.XuatExcel(tep, bao_cao);
            using var goi = ZipFile.OpenRead(tep);
            XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            XDocument Doc(string ten) { using var luong = goi.GetEntry(ten)!.Open(); return XDocument.Load(luong); }
            var workbook = Doc("xl/workbook.xml");
            ChuongTrinh.XacNhan(workbook.Descendants(ns + "sheet").Select(s => (string?)s.Attribute("name")).SequenceEqual(["TongQuan", "ChungTuNguon"]), "Excel có hai trang tổng quan và chứng từ nguồn.");
            var tong = Doc("xl/worksheets/sheet1.xml");
            var nguon = Doc("xl/worksheets/sheet2.xml");
            string tat_ca = string.Join("\n", tong.Descendants(ns + "t").Select(t => t.Value));
            ChuongTrinh.XacNhan(tat_ca.Contains("DA1") && tat_ca.Contains("DA2") && tat_ca.Contains(ly_do)
                && nguon.Descendants(ns + "t").Any(t => t.Value == ly_do), "Giữ đủ nhiều dự án, Unicode, ký hiệu XML và lý do dài hơn 255 ký tự.");
            var cac_so = tong.Descendants(ns + "c").Where(c => c.Element(ns + "v") is not null)
                .Select(c => decimal.Parse(c.Element(ns + "v")!.Value, CultureInfo.InvariantCulture)).ToList();
            ChuongTrinh.XacNhan(cac_so.Contains(1234.56m) && cac_so.Contains(100.25m) && cac_so.Contains(1134.31m), "Tiền Excel là số thật, giữ đủ hai chữ số lẻ.");
            ChuongTrinh.XacNhan(!tong.Descendants(ns + "f").Any(), "Nội dung xuất là dữ liệu đã lưu, không tạo công thức từ văn bản người nhập.");
        }
        finally { if (File.Exists(tep)) File.Delete(tep); }
        await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(() => { xuat.XuatExcel("", bao_cao); return Task.CompletedTask; });
    }
}
