using System.Globalization;
using System.IO.Compression;
using System.Xml.Linq;
using DAO;

namespace BUS;

// Xuất nội dung đã nạp trong cửa sổ; không đọc lại hoặc tính lại dữ liệu lương.
public sealed class XuatChiTietBangLuongBUS
{
    private static readonly CultureInfo van_hoa = CultureInfo.GetCultureInfo("vi-VN");
    private static readonly XNamespace bang_tinh = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace quan_he = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private sealed record DongExcel(object?[] CacO, int Kieu = 0, bool GhepO = false);

    public void XuatPDF(string duong_dan, BaoCaoChiTietBangLuong bao_cao)
    {
        KiemTra(duong_dan, bao_cao);
        new XuatBaoCaoDuAnPDFBUS().XuatChiTietBangLuongDenPdf(duong_dan, bao_cao);
    }

    public void XuatExcel(string duong_dan, BaoCaoChiTietBangLuong bao_cao)
    {
        KiemTra(duong_dan, bao_cao);
        var bl = bao_cao.BangLuong;
        var tong_quan = new List<DongExcel>
        {
            new(["BẢNG LƯƠNG CHI TIẾT"], 4, true), new([]),
            new(["Nhân viên", bl.TenNhanVien]), new(["Mã nhân viên", bl.MaNhanVien]),
            new(["Mã bảng lương", bl.Ma]), new(["Kỳ lương", $"{bl.ThangLuong:00}/{bl.NamLuong} - Quý {bl.QuyLuong}"]),
            new(["Chấm công tháng", bl.MaChamCongThang]), new(["Ngày công", bl.NgayCong]),
            new(["Lương cơ bản (đ)", bl.LuongCoBan]), new(["Trạng thái", bl.TrangThai]),
            new([bao_cao.GhiChuNguon], 5, true), new([]),
            new(["KHOẢN LƯƠNG", "NỘI DUNG / LÝ DO", "SỐ TIỀN (đ)"], 1)
        };
        foreach (var khoan in bao_cao.CacKhoan)
        {
            // Mỗi dòng giải thích có một hàng riêng để nhiều dự án không bị cắt mất.
            string[] cac_dong = khoan.NoiDung.Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < cac_dong.Length; i++)
                tong_quan.Add(new([i == 0 ? khoan.TenKhoan : "", cac_dong[i], i == 0 ? khoan.SoTien : null], khoan.LaTong ? 6 : 0));
            tong_quan.Add(new([]));
        }

        var nguon = new List<DongExcel> { new(["CHỨNG TỪ NGUỒN BẢNG LƯƠNG " + bl.Ma], 4, true) };
        foreach (var khoan in bao_cao.CacNguon)
        {
            nguon.Add(new([]));
            nguon.Add(new([khoan.TieuDe], 1, true));
            nguon.Add(new(["Số đã lưu (" + khoan.DonVi + ")", khoan.SoDaLuu]));
            if (khoan.TongNguon is decimal tong) nguon.Add(new(["Tổng chi tiết (" + khoan.DonVi + ")", tong]));
            nguon.Add(new([khoan.DienGiai], 0, true));
            nguon.Add(new([khoan.GhiChuNguon], 5, true));
            nguon.Add(new(khoan.CacCot.Cast<object?>().ToArray(), 1));
            foreach (var dong in khoan.CacDong) nguon.Add(new(dong));
            if (khoan.CacDong.Count == 0) nguon.Add(new(["Không có chứng từ nguồn phù hợp trong kỳ."], 0, true));
        }

        using var bo_nho = new MemoryStream();
        using (var goi = new ZipArchive(bo_nho, ZipArchiveMode.Create, true))
        {
            Ghi(goi, "[Content_Types].xml", XDocument.Parse("""
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
                  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
                  <Default Extension="xml" ContentType="application/xml"/>
                  <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
                  <Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>
                  <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
                  <Override PartName="/xl/worksheets/sheet2.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
                </Types>
                """));
            Ghi(goi, "_rels/.rels", CacQuanHe(("rId1", "officeDocument", "xl/workbook.xml")));
            Ghi(goi, "xl/_rels/workbook.xml.rels", CacQuanHe(("rId1", "worksheet", "worksheets/sheet1.xml"),
                ("rId2", "worksheet", "worksheets/sheet2.xml"), ("rId3", "styles", "styles.xml")));
            Ghi(goi, "xl/workbook.xml", new XDocument(new XElement(bang_tinh + "workbook",
                new XAttribute(XNamespace.Xmlns + "r", quan_he),
                new XElement(bang_tinh + "sheets", new[] { "TongQuan", "ChungTuNguon" }.Select((ten, i) =>
                    new XElement(bang_tinh + "sheet", new XAttribute("name", ten), new XAttribute("sheetId", i + 1), new XAttribute(quan_he + "id", "rId" + (i + 1))))))));
            Ghi(goi, "xl/styles.xml", TaoKieu());
            Ghi(goi, "xl/worksheets/sheet1.xml", TaoTrang(tong_quan, [30, 95, 24]));
            Ghi(goi, "xl/worksheets/sheet2.xml", TaoTrang(nguon, [26, 30, 36, 28, 48, 26, 48, 60, 24]));
        }
        File.WriteAllBytes(duong_dan, bo_nho.ToArray());
    }

    private static void KiemTra(string duong_dan, BaoCaoChiTietBangLuong bao_cao)
    {
        if (string.IsNullOrWhiteSpace(duong_dan)) throw new ArgumentException("Chọn đường dẫn xuất bảng lương.");
        ArgumentNullException.ThrowIfNull(bao_cao);
        if (bao_cao.CacKhoan.Count == 0) throw new ArgumentException("Chưa có nội dung bảng lương để xuất.");
    }

    private static void Ghi(ZipArchive goi, string ten, XDocument xml)
    {
        using var tep = goi.CreateEntry(ten).Open();
        xml.Save(tep);
    }

    private static XDocument CacQuanHe(params (string Ma, string Loai, string Dich)[] cac_quan_he)
    {
        XNamespace khong_gian = "http://schemas.openxmlformats.org/package/2006/relationships";
        return new(new XElement(khong_gian + "Relationships", cac_quan_he.Select(q => new XElement(khong_gian + "Relationship",
            new XAttribute("Id", q.Ma), new XAttribute("Type", quan_he.NamespaceName + "/" + q.Loai), new XAttribute("Target", q.Dich)))));
    }

    private static XDocument TaoTrang(List<DongExcel> cac_dong, double[] do_rong)
    {
        if (cac_dong.Count > 1048576) throw new ArgumentException("Quá giới hạn dòng của Excel.");
        var du_lieu = new XElement(bang_tinh + "sheetData");
        var ghep = new List<XElement>();
        for (int i = 0; i < cac_dong.Count; i++)
        {
            var dong = cac_dong[i];
            var hang = new XElement(bang_tinh + "row", new XAttribute("r", i + 1));
            double cao = 20;
            for (int cot = 0; cot < dong.CacO.Length; cot++)
            {
                object? gia_tri = dong.CacO[cot];
                if (gia_tri is null) continue;
                string dia_chi = (char)('A' + cot) + (i + 1).ToString(CultureInfo.InvariantCulture);
                bool la_so = gia_tri is decimal or int or double or long;
                int kieu = la_so ? dong.Kieu == 6 ? 3 : dong.Kieu == 0 ? 2 : dong.Kieu : dong.Kieu;
                var o = new XElement(bang_tinh + "c", new XAttribute("r", dia_chi), new XAttribute("s", kieu));
                string chu = gia_tri is DateTime ngay ? ngay.ToString("dd/MM/yyyy", van_hoa)
                    : Convert.ToString(gia_tri, CultureInfo.InvariantCulture) ?? "";
                if (la_so) o.Add(new XElement(bang_tinh + "v", chu));
                else
                {
                    if (chu.Length > 32767) throw new ArgumentException("Nội dung chứng từ vượt giới hạn của một ô Excel.");
                    o.Add(new XAttribute("t", "inlineStr"), new XElement(bang_tinh + "is", new XElement(bang_tinh + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), chu)));
                }
                hang.Add(o);
                double rong = dong.GhepO ? do_rong.Sum() : do_rong[cot];
                double so_dong = chu.Replace("\r\n", "\n").Split('\n').Sum(c => Math.Max(1, Math.Ceiling(c.Length / Math.Max(1, rong * 0.8))));
                cao = Math.Max(cao, so_dong * 16 + 6);
            }
            if (dong.Kieu == 4) cao = Math.Max(cao, 32);
            hang.Add(new XAttribute("ht", Math.Min(409, cao)), new XAttribute("customHeight", 1));
            du_lieu.Add(hang);
            if (dong.GhepO) ghep.Add(new XElement(bang_tinh + "mergeCell", new XAttribute("ref", $"A{i + 1}:{(char)('A' + do_rong.Length - 1)}{i + 1}")));
        }
        var trang = new XElement(bang_tinh + "worksheet",
            new XElement(bang_tinh + "sheetViews", new XElement(bang_tinh + "sheetView", new XAttribute("workbookViewId", 0), new XAttribute("showGridLines", 0))),
            new XElement(bang_tinh + "cols", do_rong.Select((rong, i) => new XElement(bang_tinh + "col", new XAttribute("min", i + 1), new XAttribute("max", i + 1), new XAttribute("width", rong), new XAttribute("customWidth", 1)))), du_lieu);
        if (ghep.Count > 0) trang.Add(new XElement(bang_tinh + "mergeCells", new XAttribute("count", ghep.Count), ghep));
        trang.Add(new XElement(bang_tinh + "pageMargins", new XAttribute("left", 0.25), new XAttribute("right", 0.25),
            new XAttribute("top", 0.4), new XAttribute("bottom", 0.4), new XAttribute("header", 0.2), new XAttribute("footer", 0.2)));
        return new(trang);
    }

    private static XDocument TaoKieu() => XDocument.Parse("""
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
