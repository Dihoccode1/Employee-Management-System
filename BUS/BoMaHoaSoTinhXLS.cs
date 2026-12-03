using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace BUS;

/// <summary>
/// Bộ đọc/ghi tệp Excel .xls không phụ thuộc thư viện ngoài:
/// - Ghi chuẩn nhị phân Excel 97-2003 (OLE2 Compound Document + BIFF8) hỗ trợ tiếng Việt UTF-16LE.
/// - Đọc được cả .xls nhị phân BIFF8, Excel 2003 XML (SpreadsheetML), HTML table .xls và CSV/TSV .xls.
/// </summary>
// Đọc và ghi Excel 97–2003 cho NhapXuatNhanVienExcelBUS.cs, gồm cả các định dạng văn bản được chấp nhận khi nhập.
internal static partial class BoMaHoaSoTinhXLS
{
    private const uint _trong_vung = 0xFFFFFFFF;
    private const uint _ket_thuc_cua_chuoi = 0xFFFFFFFE;
    private const uint _fat_vung = 0xFFFFFFFD;
    private const uint _difat_vung = 0xFFFFFFFC;
    private static readonly byte[] _ole_2_dau_nhan_dang = [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1];

    // TƯ DUY: Nhận đường dẫn, tên trang_tinh và dữ liệu để ghi một tep XLS.
    public static void GhiXLS(string tep_duong_dan, string trang_tinh_ten, IReadOnlyList<IReadOnlyList<object?>> cac_dong)
    {
        // Bước 1: Mã hóa dữ liệu BIFF8 rồi bọc vào bo_chua OLE2.
        byte[] so_tinh_luong = TaoBiff8SoTinh(trang_tinh_ten, cac_dong);
        byte[] ghep_cac_byte = NgatDongTrongOle2BoChua(so_tinh_luong);
        File.WriteAllBytes(tep_duong_dan, ghep_cac_byte);
    }

    // TƯ DUY: Nhận đường dẫn và trả về các hàng đọc được từ tep.
    public static List<List<string>> DocCacDongXLS(string tep_duong_dan)
    {
        // Bước 1: Xác định định dạng từ dữ liệu đầu tep trước khi chọn cách đọc.
        byte[] goc_cac_byte = File.ReadAllBytes(tep_duong_dan);
        if (goc_cac_byte.Length == 0)
            return [];

        if (goc_cac_byte.Length >= 8 && goc_cac_byte.AsSpan(0, 8).SequenceEqual(_ole_2_dau_nhan_dang))
        {
            byte[] so_tinh_luong = TrichXuatSoTinhLuongTuOle2(goc_cac_byte);
            return PhanTichBiff8SoTinh(so_tinh_luong);
        }

        string van_ban = GiaiMaVanBanVoiBom(goc_cac_byte);
        string da_cat = van_ban.TrimStart();

        if (da_cat.StartsWith("<?xml", StringComparison.OrdinalIgnoreCase)
            || da_cat.StartsWith("<Workbook", StringComparison.OrdinalIgnoreCase))
        {
            return PhanTichBangTinhMlXml(van_ban);
        }

        if (da_cat.Contains("<table", StringComparison.OrdinalIgnoreCase)
            && da_cat.Contains("<tr", StringComparison.OrdinalIgnoreCase))
        {
            return PhanTichHtmlBang(van_ban);
        }

        return PhanTichPhanCachVanBan(van_ban);
    }

    // TƯ DUY: Nhận tên trang_tinh và các hàng, trả về phần dữ liệu BIFF8.
    private static byte[] TaoBiff8SoTinh(string trang_tinh_ten, IReadOnlyList<IReadOnlyList<object?>> cac_dong)
    {
        // Bước 1: Chuẩn bị luồng nhị phân để ghi lần lượt các phần cơ bản.
        using var luong = new MemoryStream();
        using var bo_ghi = new BinaryWriter(luong, Encoding.Unicode, leaveOpen: true);

        GhiSoTinhCacGiaTriChung(bo_ghi);

        GhiTrangTinhConTro(bo_ghi, luong, trang_tinh_ten);

        GhiTrangTinhKichThuoc(bo_ghi, cac_dong);

        GhiTrangTinhCacO(bo_ghi, cac_dong);

        GhiCuaSo2(bo_ghi);
        GhiBanGhi(bo_ghi, 0x000A, []); // EOF Worksheet

        // Đảm bảo kích thước >= 4096 byte và chia hết cho 512 để không cần MiniStream trong OLE2.
        int toi_thieu_kich_thuoc = Math.Max(4096, (int)luong.Length);
        int da_dem_kich_thuoc = ((toi_thieu_kich_thuoc + 511) / 512) * 512;
        if (da_dem_kich_thuoc > luong.Length)
            bo_ghi.Write(new byte[da_dem_kich_thuoc - luong.Length]);

        bo_ghi.Flush();
        return luong.ToArray();
    }

    // TƯ DUY: Ghi bản ghi mở đầu cho luồng BIFF8.
    private static void GhiBof(BinaryWriter bo_ghi, ushort luong_con_loai)
    {
        // Bước 1: Đặt phiên bản và loại luồng trong phần dữ liệu của bản ghi.
        byte[] du_lieu_content = new byte[16];
        BitConverter.GetBytes((ushort)0x0600).CopyTo(du_lieu_content, 0); // BIFF8
        BitConverter.GetBytes(luong_con_loai).CopyTo(du_lieu_content, 2);
        BitConverter.GetBytes((ushort)0x0DBB).CopyTo(du_lieu_content, 4);
        BitConverter.GetBytes((ushort)0x07CC).CopyTo(du_lieu_content, 6);
        GhiBanGhi(bo_ghi, 0x0809, du_lieu_content);
    }

    // TƯ DUY: Ghi thông tin cửa sổ workbook.
    private static void GhiCuaSo1(BinaryWriter bo_ghi)
    {
        // Bước 1: Lưu các thuộc tính cửa sổ mặc định của BIFF8.
        byte[] du_lieu_content = new byte[18];
        BitConverter.GetBytes((ushort)0).CopyTo(du_lieu_content, 0);
        BitConverter.GetBytes((ushort)0).CopyTo(du_lieu_content, 2);
        BitConverter.GetBytes((ushort)15000).CopyTo(du_lieu_content, 4);
        BitConverter.GetBytes((ushort)9000).CopyTo(du_lieu_content, 6);
        BitConverter.GetBytes((ushort)0x0038).CopyTo(du_lieu_content, 8);
        BitConverter.GetBytes((ushort)1).CopyTo(du_lieu_content, 14);
        BitConverter.GetBytes((ushort)600).CopyTo(du_lieu_content, 16);
        GhiBanGhi(bo_ghi, 0x003D, du_lieu_content);
    }

    // TƯ DUY: Ghi thông tin hiển thị của trang_tinh.
    private static void GhiCuaSo2(BinaryWriter bo_ghi)
    {
        // Bước 1: Lưu cờ hiển thị mặc định sau dữ liệu ô.
        byte[] du_lieu_content = new byte[18];
        BitConverter.GetBytes((ushort)0x06B6).CopyTo(du_lieu_content, 0);
        BitConverter.GetBytes((ushort)0x0040).CopyTo(du_lieu_content, 6);
        GhiBanGhi(bo_ghi, 0x023E, du_lieu_content);
    }

    // TƯ DUY: Ghi các phông mặc định của workbook.
    private static void GhiMacDinhCacPhong(BinaryWriter bo_ghi)
    {
        // Font chuẩn (Calibri / Arial 10pt) để các trình đọc Excel ánh xạ đúng XF.
        // Bước 1: Tuân theo thứ tự bảng phông mà các định dạng ô tham chiếu.
        byte[] ten_cac_byte = Encoding.Unicode.GetBytes("Arial");
        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms);
        bw.Write((ushort)200); // 10pt
        bw.Write((ushort)0);
        bw.Write((ushort)0x7FFF);
        bw.Write((ushort)400); // thuong
        bw.Write((ushort)0);
        bw.Write((byte)0);
        bw.Write((byte)0);
        bw.Write((byte)0);
        bw.Write((byte)0);
        bw.Write((byte)"Arial".Length);
        bw.Write((byte)0x01);
        bw.Write(ten_cac_byte);
        byte[] phong_du_lieu_content = ms.ToArray();
        for (int chi_so = 0; chi_so < 4; chi_so++)
            GhiBanGhi(bo_ghi, 0x0031, phong_du_lieu_content);
    }

    // TƯ DUY: Ghi bảng định dạng ô mặc định.
    private static void GhiMacDinhXfs(BinaryWriter bo_ghi)
    {
        // Bước 1: Ghi các mục XF để các ô dùng đúng định dạng.
        byte[] kieu_xf = new byte[20];
        kieu_xf[4] = 0xF5;
        kieu_xf[5] = 0xFF;
        kieu_xf[6] = 0x20;
        kieu_xf[16] = 0xC0;
        kieu_xf[17] = 0x20;

        for (int chi_so = 0; chi_so < 15; chi_so++)
            GhiBanGhi(bo_ghi, 0x00E0, kieu_xf);

        byte[] o_xf = new byte[20];
        o_xf[4] = 0x01;
        o_xf[5] = 0x00;
        o_xf[6] = 0x20;
        o_xf[16] = 0xC0;
        o_xf[17] = 0x20;
        GhiBanGhi(bo_ghi, 0x00E0, o_xf);
    }

    // TƯ DUY: Ghi kiểu hiển thị mặc định.
    private static void GhiThuongKieu(BinaryWriter bo_ghi)
    {
        // Bước 1: Gắn định dạng Normal vào mục quy định.
        byte[] du_lieu_content = [0x00, 0x80, 0x00, 0xFF];
        GhiBanGhi(bo_ghi, 0x0293, du_lieu_content);
    }

    // TƯ DUY: Nhận hàng, cột và giá trị số để ghi ô.
    private static void GhiSoO(BinaryWriter bo_ghi, ushort dong, ushort cot, double gia_tri)
    {
        // Bước 1: Ghi vị trí trước phần số thực.
        using var ms = new MemoryStream(14);
        using var bw = new BinaryWriter(ms);
        bw.Write(dong);
        bw.Write(cot);
        bw.Write((ushort)15);
        bw.Write(gia_tri);
        GhiBanGhi(bo_ghi, 0x0203, ms.ToArray());
    }

    // TƯ DUY: Nhận hàng, cột và văn bản để ghi ô.
    private static void GhiNhanO(BinaryWriter bo_ghi, ushort dong, ushort cot, string van_ban)
    {
        // Bước 1: Mã hóa nội dung Unicode theo giới hạn ô BIFF8.
        string an_toan = van_ban.Length > 255 ? van_ban[..255] : van_ban;
        byte[] utf_16 = Encoding.Unicode.GetBytes(an_toan);
        using var ms = new MemoryStream(9 + utf_16.Length);
        using var bw = new BinaryWriter(ms);
        bw.Write(dong);
        bw.Write(cot);
        bw.Write((ushort)15);
        bw.Write((ushort)an_toan.Length);
        bw.Write((byte)0x01); // UTF-16LE
        bw.Write(utf_16);
        GhiBanGhi(bo_ghi, 0x0204, ms.ToArray());
    }

    // TƯ DUY: Nhận mã và dữ liệu, ghi một bản ghi BIFF8.
    private static void GhiBanGhi(BinaryWriter bo_ghi, ushort ban_ghi_ma, byte[] du_lieu_content)
    {
        // Bước 1: Ghi mã và độ dài trước phần dữ liệu.
        bo_ghi.Write(ban_ghi_ma);
        bo_ghi.Write((ushort)du_lieu_content.Length);
        bo_ghi.Write(du_lieu_content);
    }

    // TƯ DUY: Nhận dữ liệu workbook và trả về tep OLE2 hoàn chỉnh.
    private static byte[] NgatDongTrongOle2BoChua(byte[] so_tinh_luong)
    {
        // Bước 1: Tính số sector và vị trí luong trước khi ghi đầu tep.
        const int vung_kich_thuoc = 512;
        int so_tinh_vung_so_luong = so_tinh_luong.Length / vung_kich_thuoc;
        int fat_vung_so_luong = Math.Max(1, (1 + so_tinh_vung_so_luong + 127) / 128);
        while (fat_vung_so_luong * 128 < 1 + fat_vung_so_luong + so_tinh_vung_so_luong)
            fat_vung_so_luong++;

        int dau_so_tinh_vung = 1 + fat_vung_so_luong;
        using var ket_qua = new MemoryStream();
        using var bw = new BinaryWriter(ket_qua);

        GhiOleTieuDe(bw, vung_kich_thuoc, fat_vung_so_luong);
        GhiOleThuMuc(bw, vung_kich_thuoc, dau_so_tinh_vung, so_tinh_luong.Length);
        GhiOleFat(bw, fat_vung_so_luong, so_tinh_vung_so_luong, dau_so_tinh_vung);

        // Sectors dau_so_tinh_vung..: Workbook luong
        bw.Write(so_tinh_luong);
        bw.Flush();
        return ket_qua.ToArray();
    }

    // TƯ DUY: Nhận dữ liệu một mục và ghi vào thư mục OLE2.
    private static void GhiThuMucMuc(byte[] bo_dem, int do_lech, string ten, byte doi_tuong_loai,
        uint bat_dau_vung, uint luong_kich_thuoc, int con_ma)
    {
        // Bước 1: Ghi tên, vị trí và độ dài vào các do_lech quy định.
        byte[] ten_cac_byte = Encoding.Unicode.GetBytes(ten);
        ten_cac_byte.CopyTo(bo_dem, do_lech);
        BitConverter.GetBytes((ushort)(ten_cac_byte.Length + 2)).CopyTo(bo_dem, do_lech + 0x40);
        bo_dem[do_lech + 0x42] = doi_tuong_loai;
        bo_dem[do_lech + 0x43] = 1; // black node
        BitConverter.GetBytes(-1).CopyTo(bo_dem, do_lech + 0x44); // trai sibling
        BitConverter.GetBytes(-1).CopyTo(bo_dem, do_lech + 0x48); // right sibling
        BitConverter.GetBytes(con_ma).CopyTo(bo_dem, do_lech + 0x4C);
        BitConverter.GetBytes(bat_dau_vung).CopyTo(bo_dem, do_lech + 0x74);
        BitConverter.GetBytes(luong_kich_thuoc).CopyTo(bo_dem, do_lech + 0x78);
    }

    // TƯ DUY: Nhận tep OLE2, trả về luồng workbook bên trong.
    private static byte[] TrichXuatSoTinhLuongTuOle2(byte[] du_lieu)
    {
        // Bước 1: Đọc kích thước và vị trí các bảng dựa trên phần đầu tep.
        int vung_do_dich = BitConverter.ToUInt16(du_lieu, 0x1E);
        int nho_do_dich = BitConverter.ToUInt16(du_lieu, 0x20);
        int vung_kich_thuoc = 1 << vung_do_dich;
        int nho_vung_kich_thuoc = 1 << nho_do_dich;
        uint fat_so_luong = BitConverter.ToUInt32(du_lieu, 0x2C);
        uint dau_thu_muc_vung = BitConverter.ToUInt32(du_lieu, 0x30);
        uint nho_nguong = BitConverter.ToUInt32(du_lieu, 0x38);
        uint dau_nho_fat_vung = BitConverter.ToUInt32(du_lieu, 0x3C);
        uint dau_difat_vung = BitConverter.ToUInt32(du_lieu, 0x44);

        List<uint> fat_vung_cac_ma = DocTieuDeFatCacMa(du_lieu, fat_so_luong);
        int cac_muc_moi_vung = vung_kich_thuoc / 4;
        DocBoSungFatCacMa(du_lieu, vung_kich_thuoc, cac_muc_moi_vung, dau_difat_vung, fat_so_luong, fat_vung_cac_ma);
        List<uint> fat = DocFatCacMuc(du_lieu, vung_kich_thuoc, cac_muc_moi_vung, fat_vung_cac_ma);
        byte[] thu_muc_cac_byte = DocChuoi(du_lieu, fat, dau_thu_muc_vung, vung_kich_thuoc, int.MaxValue);
        DocNhoLuuTru(du_lieu, fat, thu_muc_cac_byte, vung_kich_thuoc, dau_nho_fat_vung, out byte[]? nho_luong, out List<uint> minifat);
        return DocSoTinhMuc(du_lieu, thu_muc_cac_byte, fat, vung_kich_thuoc, nho_luong, minifat, nho_vung_kich_thuoc, nho_nguong);
    }

    // TƯ DUY: Nhận bảng FAT và vị trí bắt đầu, trả về byte trong chuỗi sector.
    private static byte[] DocChuoi(byte[] du_lieu, List<uint> fat, uint bat_dau_vung, int vung_kich_thuoc, int toi_da_cac_byte)
    {
        // Bước 1: Đi lần lượt theo mục FAT đến hết chuỗi hoặc đủ số byte.
        using var ms = new MemoryStream();
        uint con_tro = bat_dau_vung;
        int bao_ve = 0;
        while (con_tro < fat.Count && con_tro != _ket_thuc_cua_chuoi && con_tro != _trong_vung && bao_ve++ < 1_000_000)
        {
            int chuc_vu = 512 + (int)con_tro * vung_kich_thuoc;
            if (chuc_vu + vung_kich_thuoc <= du_lieu.Length)
                ms.Write(du_lieu, chuc_vu, vung_kich_thuoc);
            else if (chuc_vu < du_lieu.Length)
                ms.Write(du_lieu, chuc_vu, du_lieu.Length - chuc_vu);

            if (ms.Length >= toi_da_cac_byte)
                break;
            con_tro = fat[(int)con_tro];
        }

        byte[] ket_qua = ms.ToArray();
        if (toi_da_cac_byte < ket_qua.Length)
            Array.Resize(ref ket_qua, toi_da_cac_byte);
        return ket_qua;
    }

    // TƯ DUY: Nhận mini FAT và vị trí đầu, trả về byte trong chuỗi sector nhỏ.
    private static byte[] DocNhoChuoi(byte[] nho_luong, List<uint> minifat, uint bat_dau_vung, int nho_vung_kich_thuoc, int do_dai)
    {
        // Bước 1: Giới hạn số byte theo độ dài dữ liệu được khai báo.
        using var ms = new MemoryStream(do_dai);
        uint con_tro = bat_dau_vung;
        int bao_ve = 0;
        while (con_tro < minifat.Count && con_tro != _ket_thuc_cua_chuoi && con_tro != _trong_vung && bao_ve++ < 1_000_000)
        {
            int chuc_vu = (int)con_tro * nho_vung_kich_thuoc;
            if (chuc_vu + nho_vung_kich_thuoc <= nho_luong.Length)
                ms.Write(nho_luong, chuc_vu, nho_vung_kich_thuoc);
            else if (chuc_vu < nho_luong.Length)
                ms.Write(nho_luong, chuc_vu, nho_luong.Length - chuc_vu);

            if (ms.Length >= do_dai)
                break;
            con_tro = minifat[(int)con_tro];
        }

        byte[] ket_qua = ms.ToArray();
        if (do_dai < ket_qua.Length)
            Array.Resize(ref ket_qua, do_dai);
        return ket_qua;
    }

    // TƯ DUY: Nhận luồng BIFF8, trả về dữ liệu của trang_tinh đầu.
    private static List<List<string>> PhanTichBiff8SoTinh(byte[] luong)
    {
        // Bước 1: Giải mã các bản ghi theo thứ tự xuất hiện.
        // Bước 2: Đọc bảng định dạng trước, sau đó giải mã các ô thuộc trang_tinh đầu.
        List<(ushort ma, byte[] du_lieu_content)> cac_ban_ghi = DocBiffCacBanGhi(luong);
        DinhDangBIFF cac_dinh_dang = DocBiffCacDinhDang(cac_ban_ghi);
        CacOTrangTinh trang_tinh = DocDauTrangTinh(cac_ban_ghi, cac_dinh_dang);
        return TaoTrangTinhCacDong(trang_tinh);
    }

    // TƯ DUY: Nhận dữ liệu nhị phân, trả về các bản ghi BIFF8 theo thứ tự.
    private static List<(ushort ma, byte[] du_lieu_content)> DocBiffCacBanGhi(byte[] luong)
    {
        // Bước 1: Dùng độ dài của bản ghi để xác định ranh giới kế tiếp.
        var danh_sach = new List<(ushort, byte[])>();
        int chuc_vu = 0;
        while (chuc_vu + 4 <= luong.Length)
        {
            ushort id = BitConverter.ToUInt16(luong, chuc_vu);
            ushort do_dai = BitConverter.ToUInt16(luong, chuc_vu + 2);
            chuc_vu += 4;
            if (id == 0 && do_dai == 0 && chuc_vu > 16)
                break;
            int lay = Math.Min(do_dai, luong.Length - chuc_vu);
            byte[] du_lieu_content = new byte[lay];
            Buffer.BlockCopy(luong, chuc_vu, du_lieu_content, 0, lay);
            danh_sach.Add((id, du_lieu_content));
            chuc_vu += lay;
        }
        return danh_sach;
    }

    // TƯ DUY: Nhận các bản ghi của bảng chuỗi, trả về danh sách chuỗi BIFF8.
    private static List<string> PhanTichSstVoiCacPhanTiep(List<(ushort ma, byte[] du_lieu_content)> cac_ban_ghi, int sst_chi_so)
    {
        // Bước 1: Gom bản ghi đầu và các đoạn CONTINUE ngay sau nó.
        var cac_lat_cat = new List<byte[]> { cac_ban_ghi[sst_chi_so].du_lieu_content };
        for (int i = sst_chi_so + 1; i < cac_ban_ghi.Count && cac_ban_ghi[i].ma == 0x003C; i++)
            cac_lat_cat.Add(cac_ban_ghi[i].du_lieu_content);
        if (cac_lat_cat[0].Length < 8)
        {
            return new List<string>();
        }

        // Bước 2: Đọc từng chuỗi theo số mục khai báo và vị trí hiện tại.
        int duy_nhat_so_luong = BitConverter.ToInt32(cac_lat_cat[0], 4);
        List<string> ket_qua = new List<string>(duy_nhat_so_luong);
        BoDocChuoiDungChung bo_doc = new BoDocChuoiDungChung(cac_lat_cat);
        for (int chuoi_chi_so = 0; chuoi_chi_so < duy_nhat_so_luong && bo_doc.CoTiepTheoChuoi(); chuoi_chi_so++)
        {
            ket_qua.Add(bo_doc.DocChuoi());
        }

        return ket_qua;
    }

    // Theo dõi vị trí byte qua các đoạn SST và CONTINUE để đọc chuỗi BIFF8.
    private sealed class BoDocChuoiDungChung
    {
        private readonly List<byte[]> _cac_lat_cat;
        private int _lat_cat_chi_so;
        private int _do_lech = 8;

        // TƯ DUY: Nhận các đoạn dữ liệu và khởi tạo vị trí đọc chuỗi.
        public BoDocChuoiDungChung(List<byte[]> cac_lat_cat)
        {
            // Bước 1: Giữ các đoạn và bắt đầu sau tám byte đếm.
            _cac_lat_cat = cac_lat_cat;
        }

        // TƯ DUY: Trả về true nếu còn đủ dữ liệu cho phần đầu chuỗi tiếp theo.
        public bool CoTiepTheoChuoi()
        {
            // Bước 1: Ở đoạn cuối, cần đủ ba byte cho số ký tự và cờ.
            return _lat_cat_chi_so < _cac_lat_cat.Count &&
                (_lat_cat_chi_so != _cac_lat_cat.Count - 1 || _do_lech + 3 <= _cac_lat_cat[_lat_cat_chi_so].Length);
        }

        // TƯ DUY: Đọc chuỗi hiện tại và đưa vị trí đọc sang chuỗi tiếp theo.
        public string DocChuoi()
        {
            // Bước 1: Đọc số ký tự, cách mã hóa và độ dài thông tin định dạng.
            int ky_tu_so_luong = DocUNguyen16();
            byte cac_co = DocByte();
            bool dung_unicode = (cac_co & 0x01) != 0;
            int dinh_dang_cac_doan = (cac_co & 0x08) != 0 ? DocUNguyen16() : 0;
            int mo_rong_do_dai = (cac_co & 0x04) != 0 ? (int)DocUNguyen32() : 0;

            // Bước 2: Giữ nội dung chuỗi và bỏ thông tin định dạng đi kèm.
            string van_ban = DocCacKyTu(ky_tu_so_luong, dung_unicode);
            BoQuaDinhDang(dinh_dang_cac_doan * 4 + mo_rong_do_dai);
            return van_ban;
        }

        // TƯ DUY: Nhận số ký tự và cờ Unicode, trả về nội dung của chuỗi.
        private string DocCacKyTu(int ky_tu_so_luong, bool dung_unicode)
        {
            // Bước 1: Đọc lần lượt và đổi mã hóa nếu chuyển sang đoạn mới.
            var sb = new StringBuilder(ky_tu_so_luong);
            int con_lai = ky_tu_so_luong;
            while (con_lai > 0)
            {
                if (!DiChuyenDenKyTuDuLieu(ref dung_unicode))
                {
                    break;
                }

                int cac_byte_moi_ky_tu = dung_unicode ? 2 : 1;
                int kha_dung_cac_ky_tu = (_cac_lat_cat[_lat_cat_chi_so].Length - _do_lech) / cac_byte_moi_ky_tu;
                int cac_ky_tu_den_doc = Math.Min(con_lai, kha_dung_cac_ky_tu);
                if (cac_ky_tu_den_doc <= 0)
                    break;

                if (dung_unicode)
                    sb.Append(Encoding.Unicode.GetString(_cac_lat_cat[_lat_cat_chi_so], _do_lech, cac_ky_tu_den_doc * 2));
                else
                    sb.Append(Encoding.Latin1.GetString(_cac_lat_cat[_lat_cat_chi_so], _do_lech, cac_ky_tu_den_doc));

                _do_lech += cac_ky_tu_den_doc * cac_byte_moi_ky_tu;
                con_lai -= cac_ky_tu_den_doc;
            }
            return sb.ToString();
        }

        // TƯ DUY: Cập nhật cờ Unicode khi chuyển đoạn và báo còn dữ liệu để đọc.
        private bool DiChuyenDenKyTuDuLieu(ref bool dung_unicode)
        {
            // Bước 1: Tiếp tục dùng cờ cũ nếu đoạn hiện tại còn dữ liệu.
            if (_do_lech < _cac_lat_cat[_lat_cat_chi_so].Length)
            {
                return true;
            }

            // Bước 2: Đọc cờ ở đầu đoạn nối tiếp nếu còn đoạn.
            _lat_cat_chi_so++;
            _do_lech = 0;
            if (_lat_cat_chi_so >= _cac_lat_cat.Count)
            {
                return false;
            }
            dung_unicode = (DocByte() & 0x01) != 0;
            return true;
        }

        // TƯ DUY: Nhận số byte định dạng rồi đưa vị trí đọc qua số byte đó.
        private void BoQuaDinhDang(int cac_byte_den_bo_qua)
        {
            // Bước 1: Bỏ phần còn lại trong từng đoạn rồi chuyển sang đoạn kế tiếp.
            while (cac_byte_den_bo_qua > 0 && _lat_cat_chi_so < _cac_lat_cat.Count)
            {
                int buoc = Math.Min(cac_byte_den_bo_qua, _cac_lat_cat[_lat_cat_chi_so].Length - _do_lech);
                _do_lech += buoc;
                cac_byte_den_bo_qua -= buoc;
                if (cac_byte_den_bo_qua > 0)
                {
                    _lat_cat_chi_so++;
                    _do_lech = 0;
                }
            }
        }

        // TƯ DUY: Đọc và trả về byte hiện tại, dịch vị trí sang byte kế tiếp.
        private byte DocByte()
        {
            // Bước 1: Qua đầu đoạn sau khi đã hết byte của đoạn hiện tại.
            while (_do_lech >= _cac_lat_cat[_lat_cat_chi_so].Length)
            {
                _lat_cat_chi_so++;
                _do_lech = 0;
            }
            return _cac_lat_cat[_lat_cat_chi_so][_do_lech++];
        }

        // TƯ DUY: Đọc hai byte và trả về số nguyên 16 bit.
        private ushort DocUNguyen16()
        {
            // Bước 1: Ghép byte thấp trước, byte cao sau.
            return (ushort)(DocByte() | (DocByte() << 8));
        }
        // TƯ DUY: Đọc bốn byte và trả về số nguyên 32 bit.
        private uint DocUNguyen32()
        {
            // Bước 1: Ghép từ byte thấp đến byte cao theo định dạng BIFF8.
            return (uint)(DocByte() | (DocByte() << 8) | (DocByte() << 16) | (DocByte() << 24));
        }
    }

    // TƯ DUY: Nhận dữ liệu và vị trí, trả về chuỗi Unicode đã đọc.
    private static string DocBiff8UnicodeChuoi16(byte[] bo_dem, ref int chuc_vu)
    {
        // Bước 1: Đọc số ký tự và cờ trước khi giải mã chữ.
        if (chuc_vu + 3 > bo_dem.Length)
            return string.Empty;

        int ky_tu_so_luong = BitConverter.ToUInt16(bo_dem, chuc_vu);
        byte cac_co = bo_dem[chuc_vu + 2];
        chuc_vu += 3;
        bool dung_unicode = (cac_co & 0x01) != 0;
        if ((cac_co & 0x08) != 0) chuc_vu += 2;
        if ((cac_co & 0x04) != 0) chuc_vu += 4;

        int byte_so_luong = ky_tu_so_luong * (dung_unicode ? 2 : 1);
        int an_toan_cac_byte = Math.Min(byte_so_luong, Math.Max(0, bo_dem.Length - chuc_vu));
        string van_ban = dung_unicode
            ? Encoding.Unicode.GetString(bo_dem, chuc_vu, an_toan_cac_byte)
            : Encoding.Latin1.GetString(bo_dem, chuc_vu, an_toan_cac_byte);
        chuc_vu += an_toan_cac_byte;
        return van_ban;
    }

    // TƯ DUY: Nhận mã RK, trả về giá trị số tương ứng.
    private static double GiaiMaRk(uint rk)
    {
        // Bước 1: Đọc các bit cờ để chọn số nguyên, số thực và hệ số chia.
        bool chia_100 = (rk & 0x01) != 0;
        bool la_nguyen = (rk & 0x02) != 0;
        double gia_tri = la_nguyen
            ? ((int)(rk & 0xFFFFFFFC)) >> 2
            : BitConverter.Int64BitsToDouble(((long)(rk & 0xFFFFFFFC)) << 32);
        return chia_100 ? gia_tri / 100.0 : gia_tri;
    }

    // TƯ DUY: Nhận số, kiểu ô và hệ ngày, trả về chuỗi hiển thị.
    private static string DinhDangSoO(double so, int xf_chi_so, List<int> xf_dinh_dang_cac_ma,
        Dictionary<int, string> tuy_chinh_cac_dinh_dang, bool la_1904)
    {
        // Bước 1: Kiểm tra định dạng ngày trước khi định dạng như số.
        int dinh_dang_ma = xf_chi_so >= 0 && xf_chi_so < xf_dinh_dang_cac_ma.Count ? xf_dinh_dang_cac_ma[xf_chi_so] : 0;
        if (LaNgayDinhDang(dinh_dang_ma, tuy_chinh_cac_dinh_dang) && so >= 1 && so < 2958466)
        {
            DateTime dt = la_1904
                ? new DateTime(1904, 1, 1).AddDays(so)
                : DateTime.FromOADate(so);
            return dt.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        }

        decimal thap_phan = Math.Round((decimal)so, 2);
        return thap_phan.ToString("0.##", CultureInfo.InvariantCulture);
    }

    // TƯ DUY: Nhận mã định dạng và các mẫu tùy chỉnh, trả về true nếu biểu diễn ngày.
    private static bool LaNgayDinhDang(int dinh_dang_ma, Dictionary<int, string> tuy_chinh_cac_dinh_dang)
    {
        // Bước 1: Xét mã dựng sẵn rồi xét mẫu do workbook khai báo.
        if (dinh_dang_ma is (>= 14 and <= 22) or (>= 45 and <= 47))
            return true;

        if (tuy_chinh_cac_dinh_dang.TryGetValue(dinh_dang_ma, out string? dinh_dang))
            return dinh_dang.Contains('y', StringComparison.OrdinalIgnoreCase) && dinh_dang.Contains('d', StringComparison.OrdinalIgnoreCase);

        return false;
    }

    // TƯ DUY: Nhận tọa độ và giá trị ô, cập nhật lưới và giới hạn hàng cột.
    private static void DatO(Dictionary<(int dong, int cot), string> cac_o, int dong, int cot, string gia_tri, ref int toi_da_dong, ref int toi_da_cot)
    {
        // Bước 1: Lưu giá trị đồng thời cập nhật vị trí xa nhất đã đọc.
        cac_o[(dong, cot)] = gia_tri;
        if (dong > toi_da_dong) toi_da_dong = dong;
        if (cot > toi_da_cot) toi_da_cot = cot;
    }

    // TƯ DUY: Nhận XML bảng tính, trả về các hàng ở bảng đầu tiên.
    private static List<List<string>> PhanTichBangTinhMlXml(string xml_van_ban)
    {
        // Bước 1: Tìm phần tử bảng rồi đọc các hàng theo thứ tự.
        var tai_lieu = XDocument.Parse(xml_van_ban);
        XNamespace ss = "urn:schemas-microsoft-com:office:spreadsheet";
        XElement? trang_tinh = tai_lieu.Root?.Element(ss + "Worksheet") ?? tai_lieu.Root?.Elements().FirstOrDefault(e => e.Name.LocalName == "Worksheet");
        XElement? bang = trang_tinh?.Element(ss + "Table") ?? trang_tinh?.Elements().FirstOrDefault(e => e.Name.LocalName == "Table");
        if (bang is null)
            return [];

        var ket_qua = new List<List<string>>();
        foreach (XElement dong_phan_tu in bang.Elements().Where(e => e.Name.LocalName == "Row"))
        {
            List<string> dong = DocBangTinhMlDong(dong_phan_tu);
            ket_qua.Add(dong);
        }
        return ket_qua;
    }

    // TƯ DUY: Nhận hàng XML, trả về các ô theo thứ tự cột.
    private static List<string> DocBangTinhMlDong(XElement dong_phan_tu)
    {
        // Bước 1: Điền ô trống nếu chỉ số cột bỏ qua một vị trí.
        var dong = new List<string>();
        int cot_con_tro = 1;
        foreach (XElement o_phan_tu in dong_phan_tu.Elements().Where(e => e.Name.LocalName == "Cell"))
        {
            string? chi_so_thuoc_tinh = o_phan_tu.Attributes().FirstOrDefault(a => a.Name.LocalName == "Index")?.Value;
            if (int.TryParse(chi_so_thuoc_tinh, out int tuong_minh_chi_so) && tuong_minh_chi_so > cot_con_tro)
            {
                while (cot_con_tro < tuong_minh_chi_so)
                {
                    dong.Add(string.Empty);
                    cot_con_tro++;
                }
            }
            XElement? du_lieu_phan_tu = o_phan_tu.Elements().FirstOrDefault(e => e.Name.LocalName == "Data");
            dong.Add(du_lieu_phan_tu?.Value ?? string.Empty);
            cot_con_tro++;
        }
        return dong;
    }

    // TƯ DUY: Nhận HTML và trả về các hàng của bảng.
    private static List<List<string>> PhanTichHtmlBang(string html_van_ban)
    {
        // Bước 1: Tách hàng, tách ô và giải mã ký tự HTML.
        var ket_qua = new List<List<string>>();
        foreach (Match tr in TrBieuThucChinhQuy().Matches(html_van_ban))
        {
            var dong = new List<string>();
            foreach (Match td in TdBieuThucChinhQuy().Matches(tr.Groups[1].Value))
            {
                string lam_sach = TheBieuThucChinhQuy().Replace(td.Groups[1].Value, string.Empty);
                dong.Add(WebUtility.HtmlDecode(lam_sach).Trim());
            }
            if (dong.Count > 0)
                ket_qua.Add(dong);
        }
        return ket_qua;
    }

    // TƯ DUY: Nhận văn bản phân cột, trả về các hàng đã tách.
    private static List<List<string>> PhanTichPhanCachVanBan(string van_ban)
    {
        // Bước 1: Xác định dấu phân cách rồi đọc từng dòng có nội dung.
        var ket_qua = new List<List<string>>();
        using var bo_doc = new StringReader(van_ban);
        char? dau_phan_cach = null;
        string? dong;
        while ((dong = bo_doc.ReadLine()) is not null)
        {
            if (string.IsNullOrWhiteSpace(dong))
                continue;
            dau_phan_cach ??= dong.Contains('\t') ? '\t' : ',';
            ket_qua.Add(TachCsvDong(dong, dau_phan_cach.Value));
        }
        return ket_qua;
    }

    // TƯ DUY: Nhận một dòng và dấu phân cách, trả về danh sách giá trị.
    private static List<string> TachCsvDong(string dong, char dau_phan_cach)
    {
        // Bước 1: Giữ dấu phân cách bên trong cặp ngoặc kép như nội dung ô.
        var cac_truong = new List<string>();
        var hien_tai = new StringBuilder();
        bool trong_dau_nhay = false;
        for (int i = 0; i < dong.Length; i++)
        {
            char ch = dong[i];
            if (ch == '"')
            {
                if (trong_dau_nhay && i + 1 < dong.Length && dong[i + 1] == '"')
                {
                    hien_tai.Append('"');
                    i++;
                }
                else
                    trong_dau_nhay = !trong_dau_nhay;
            }
            else if (ch == dau_phan_cach && !trong_dau_nhay)
            {
                cac_truong.Add(hien_tai.ToString());
                hien_tai.Clear();
            }
            else
                hien_tai.Append(ch);
        }
        cac_truong.Add(hien_tai.ToString());
        return cac_truong;
    }

    // TƯ DUY: Nhận byte văn bản, trả về chuỗi theo kiểu mã hóa nhận diện được.
    private static string GiaiMaVanBanVoiBom(byte[] cac_byte)
    {
        // Bước 1: Kiểm tra byte đầu để chọn cách giải mã.
        if (cac_byte.Length >= 2 && cac_byte[0] == 0xFF && cac_byte[1] == 0xFE)
            return Encoding.Unicode.GetString(cac_byte, 2, cac_byte.Length - 2);
        if (cac_byte.Length >= 2 && cac_byte[0] == 0xFE && cac_byte[1] == 0xFF)
            return Encoding.BigEndianUnicode.GetString(cac_byte, 2, cac_byte.Length - 2);
        if (cac_byte.Length >= 3 && cac_byte[0] == 0xEF && cac_byte[1] == 0xBB && cac_byte[2] == 0xBF)
            return Encoding.UTF8.GetString(cac_byte, 3, cac_byte.Length - 3);
        return Encoding.UTF8.GetString(cac_byte);
    }

    // TƯ DUY: Cung cấp biểu thức nhận diện hàng trong HTML.
    [GeneratedRegex(@"<tr[^>]*>(.*?)</tr>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex TrBieuThucChinhQuy();

    // TƯ DUY: Cung cấp biểu thức nhận diện ô trong HTML.
    [GeneratedRegex(@"<t[hd][^>]*>(.*?)</t[hd]>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex TdBieuThucChinhQuy();

    // TƯ DUY: Cung cấp biểu thức nhận diện thẻ cần bỏ khỏi nội dung ô.
    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex TheBieuThucChinhQuy();

    // TƯ DUY: Nhận bộ ghi và tạo các bản ghi cấu hình dùng chung của workbook.
    private static void GhiSoTinhCacGiaTriChung(BinaryWriter bo_ghi)
    {
        // Bước 1: Ghi cấu hình trước để sheet có thể tham chiếu bảng mã, phông và định dạng.
        // 1. Globals Substream
        GhiBof(bo_ghi, 0x0005);
        GhiBanGhi(bo_ghi, 0x00E1, BitConverter.GetBytes((ushort)0x04B0)); // INTERFACEHDR
        GhiBanGhi(bo_ghi, 0x00C1, new byte[2]); // MMS
        GhiBanGhi(bo_ghi, 0x00E2, []); // INTERFACEEND
        GhiBanGhi(bo_ghi, 0x0042, BitConverter.GetBytes((ushort)1200)); // CODEPAGE UTF-16LE
        GhiBanGhi(bo_ghi, 0x0161, new byte[2]); // DSF
        GhiCuaSo1(bo_ghi);
        GhiMacDinhCacPhong(bo_ghi);
        GhiMacDinhXfs(bo_ghi);
        GhiThuongKieu(bo_ghi);
    }

    // TƯ DUY: Nhận tên trang_tinh và luồng, ghi mục trang_tinh rồi điền lại địa chỉ của nó.
    private static void GhiTrangTinhConTro(BinaryWriter bo_ghi, MemoryStream luong, string trang_tinh_ten)
    {
        // Bước 1: Giới hạn tên theo BIFF8 trước khi ghi mục vào phần cấu hình.
        string an_toan_trang_tinh_ten = string.IsNullOrWhiteSpace(trang_tinh_ten) ? "NhanVien" : trang_tinh_ten.Trim();
        if (an_toan_trang_tinh_ten.Length > 31)
            an_toan_trang_tinh_ten = an_toan_trang_tinh_ten[..31];

        // Giữ vị trí do_lech để điền địa chỉ BOF của trang_tinh sau khi ghi xong Globals.
        byte[] trang_tinh_ten_cac_byte = Encoding.Unicode.GetBytes(an_toan_trang_tinh_ten);
        long trang_tinh_con_tro_chuc_vu = luong.Position + 4;
        using (var trang_tinh_muc_luong = new MemoryStream())
        using (var trang_tinh_muc_bo_ghi = new BinaryWriter(trang_tinh_muc_luong))
        {
            trang_tinh_muc_bo_ghi.Write((uint)0); // lbPlyPos placeholder
            trang_tinh_muc_bo_ghi.Write((ushort)0); // grbit visible trang_tinh
            trang_tinh_muc_bo_ghi.Write((byte)an_toan_trang_tinh_ten.Length);
            trang_tinh_muc_bo_ghi.Write((byte)0x01); // UTF-16LE
            trang_tinh_muc_bo_ghi.Write(trang_tinh_ten_cac_byte);
            GhiBanGhi(bo_ghi, 0x0085, trang_tinh_muc_luong.ToArray()); // BOUNDSHEET
        }

        GhiBanGhi(bo_ghi, 0x000A, []); // EOF Globals

        uint trang_tinh_bat_dau_do_lech = (uint)luong.Position;
        long ket_thuc_chuc_vu = luong.Position;
        luong.Position = trang_tinh_con_tro_chuc_vu;
        bo_ghi.Write(trang_tinh_bat_dau_do_lech);
        luong.Position = ket_thuc_chuc_vu;
    }

    // TƯ DUY: Nhận dữ liệu hàng và ghi kích thước của trang_tinh.
    private static void GhiTrangTinhKichThuoc(BinaryWriter bo_ghi, IReadOnlyList<IReadOnlyList<object?>> cac_dong)
    {
        // Bước 1: Đếm số cột lớn nhất để khai báo vùng chứa dữ liệu.
        // 2. Worksheet Substream
        GhiBof(bo_ghi, 0x0010);

        int toi_da_cot_so_luong = 0;
        foreach (IReadOnlyList<object?> dong in cac_dong)
        {
            if (dong.Count > toi_da_cot_so_luong)
                toi_da_cot_so_luong = dong.Count;
        }

        using (var kich_thuoc_luong = new MemoryStream())
        using (var kich_thuoc_bo_ghi = new BinaryWriter(kich_thuoc_luong))
        {
            kich_thuoc_bo_ghi.Write((uint)0);
            kich_thuoc_bo_ghi.Write((uint)cac_dong.Count);
            kich_thuoc_bo_ghi.Write((ushort)0);
            kich_thuoc_bo_ghi.Write((ushort)toi_da_cot_so_luong);
            kich_thuoc_bo_ghi.Write((ushort)0);
            GhiBanGhi(bo_ghi, 0x0200, kich_thuoc_luong.ToArray()); // DIMENSIONS
        }
    }

    // TƯ DUY: Nhận các hàng và ghi từng ô theo kiểu dữ liệu tương ứng.
    private static void GhiTrangTinhCacO(BinaryWriter bo_ghi, IReadOnlyList<IReadOnlyList<object?>> cac_dong)
    {
        // Bước 1: Duyệt theo hàng và cột để giữ nguyên vị trí của từng giá trị.
        for (int dong_chi_so = 0; dong_chi_so < cac_dong.Count; dong_chi_so++)
        {
            IReadOnlyList<object?> dong = cac_dong[dong_chi_so];
            for (int cot_chi_so = 0; cot_chi_so < dong.Count; cot_chi_so++)
            {
                object? gia_tri = dong[cot_chi_so];
                if (gia_tri is null)
                    continue;

                if (gia_tri is decimal thap_phan_gia_tri)
                    GhiSoO(bo_ghi, (ushort)dong_chi_so, (ushort)cot_chi_so, (double)thap_phan_gia_tri);
                else if (gia_tri is double so_thuc_gia_tri)
                    GhiSoO(bo_ghi, (ushort)dong_chi_so, (ushort)cot_chi_so, so_thuc_gia_tri);
                else if (gia_tri is int nguyen_gia_tri)
                    GhiSoO(bo_ghi, (ushort)dong_chi_so, (ushort)cot_chi_so, nguyen_gia_tri);
                else if (gia_tri is DateTime ngay_gia_tri)
                    GhiNhanO(bo_ghi, (ushort)dong_chi_so, (ushort)cot_chi_so, ngay_gia_tri.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
                else
                    GhiNhanO(bo_ghi, (ushort)dong_chi_so, (ushort)cot_chi_so, gia_tri.ToString() ?? string.Empty);
            }
        }
    }

    // TƯ DUY: Nhận kích thước sector và số sector FAT để ghi phần đầu OLE2.
    private static void GhiOleTieuDe(BinaryWriter bw, int vung_kich_thuoc, int fat_vung_so_luong)
    {
        // Bước 1: Điền vị trí các bảng và dấu hiệu định dạng vào đúng do_lech.
        // OLE2 Header (512 cac_byte)
        byte[] tieu_de = new byte[vung_kich_thuoc];
        _ole_2_dau_nhan_dang.CopyTo(tieu_de, 0);
        BitConverter.GetBytes((ushort)0x003E).CopyTo(tieu_de, 0x18);
        BitConverter.GetBytes((ushort)0x0003).CopyTo(tieu_de, 0x1A);
        BitConverter.GetBytes((ushort)0xFFFE).CopyTo(tieu_de, 0x1C);
        BitConverter.GetBytes((ushort)9).CopyTo(tieu_de, 0x1E);
        BitConverter.GetBytes((ushort)6).CopyTo(tieu_de, 0x20);
        BitConverter.GetBytes((uint)fat_vung_so_luong).CopyTo(tieu_de, 0x2C);
        BitConverter.GetBytes((uint)0).CopyTo(tieu_de, 0x30); // Directory at sector 0
        BitConverter.GetBytes((uint)4096).CopyTo(tieu_de, 0x38);
        BitConverter.GetBytes(_ket_thuc_cua_chuoi).CopyTo(tieu_de, 0x3C);
        BitConverter.GetBytes((uint)0).CopyTo(tieu_de, 0x40);
        BitConverter.GetBytes(_ket_thuc_cua_chuoi).CopyTo(tieu_de, 0x44);
        BitConverter.GetBytes((uint)0).CopyTo(tieu_de, 0x48);

        for (int chi_so = 0; chi_so < 109; chi_so++)
        {
            uint gia_tri = chi_so < fat_vung_so_luong ? (uint)(1 + chi_so) : _trong_vung;
            BitConverter.GetBytes(gia_tri).CopyTo(tieu_de, 0x4C + chi_so * 4);
        }
        bw.Write(tieu_de);
    }

    // TƯ DUY: Nhận kích thước và vị trí dữ liệu để ghi thư mục OLE2.
    private static void GhiOleThuMuc(BinaryWriter bw, int vung_kich_thuoc, int dau_so_tinh_vung, int so_tinh_do_dai)
    {
        // Bước 1: Ghi mục gốc, mục Workbook và các mục trống theo đúng vị trí.
        // Sector 0: Directory Sector (4 entries x 128 cac_byte)
        byte[] thu_muc_vung = new byte[vung_kich_thuoc];
        GhiThuMucMuc(thu_muc_vung, 0, "Root Entry", 5, _ket_thuc_cua_chuoi, 0, con_ma: 1);
        GhiThuMucMuc(thu_muc_vung, 128, "Workbook", 2, (uint)dau_so_tinh_vung, (uint)so_tinh_do_dai, con_ma: -1);
        for (int o_trong = 2; o_trong < 4; o_trong++)
        {
            int do_lech = o_trong * 128;
            BitConverter.GetBytes(-1).CopyTo(thu_muc_vung, do_lech + 0x44);
            BitConverter.GetBytes(-1).CopyTo(thu_muc_vung, do_lech + 0x48);
            BitConverter.GetBytes(-1).CopyTo(thu_muc_vung, do_lech + 0x4C);
        }
        bw.Write(thu_muc_vung);
    }

    // TƯ DUY: Nhận thông tin sector để ghi bảng FAT của bo_chua.
    private static void GhiOleFat(BinaryWriter bw, int fat_vung_so_luong, int so_tinh_vung_so_luong, int dau_so_tinh_vung)
    {
        // Bước 1: Đánh dấu các sector hệ thống và nối các sector của workbook theo thứ tự.
        // Sectors 1..fat_vung_so_luong: FAT
        int tong_fat_cac_o_trong = fat_vung_so_luong * 128;
        uint[] fat = new uint[tong_fat_cac_o_trong];
        Array.Fill(fat, _trong_vung);
        fat[0] = _ket_thuc_cua_chuoi;
        for (int chi_so = 0; chi_so < fat_vung_so_luong; chi_so++)
            fat[1 + chi_so] = _fat_vung;
        for (int chi_so = 0; chi_so < so_tinh_vung_so_luong; chi_so++)
            fat[dau_so_tinh_vung + chi_so] = chi_so == so_tinh_vung_so_luong - 1 ? _ket_thuc_cua_chuoi : (uint)(dau_so_tinh_vung + chi_so + 1);

        foreach (uint muc in fat)
            bw.Write(muc);
    }

    // TƯ DUY: Nhận phần đầu OLE2, trả về các sector FAT khai báo trực tiếp.
    private static List<uint> DocTieuDeFatCacMa(byte[] du_lieu, uint fat_so_luong)
    {
        // Bước 1: Bỏ các mục trống và dừng khi đủ số sector khai báo.
        var fat_vung_cac_ma = new List<uint>();
        for (int chi_so = 0; chi_so < 109 && fat_vung_cac_ma.Count < fat_so_luong; chi_so++)
        {
            uint vung_ma = BitConverter.ToUInt32(du_lieu, 0x4C + chi_so * 4);
            if (vung_ma != _trong_vung)
                fat_vung_cac_ma.Add(vung_ma);
        }
        return fat_vung_cac_ma;
    }

    // TƯ DUY: Nhận thông tin DIFAT và bổ sung các sector FAT vượt sức chứa phần đầu.
    private static void DocBoSungFatCacMa(byte[] du_lieu, int vung_kich_thuoc, int cac_muc_moi_vung,
        uint dau_difat_vung, uint fat_so_luong, List<uint> fat_vung_cac_ma)
    {
        // Bước 1: Mỗi sector DIFAT chỉ tới sector tiếp theo ở mục cuối.
        uint difat_vung = dau_difat_vung;
        while (difat_vung != _ket_thuc_cua_chuoi && difat_vung != _trong_vung && fat_vung_cac_ma.Count < fat_so_luong)
        {
            int chuc_vu = 512 + (int)difat_vung * vung_kich_thuoc;
            if (chuc_vu + vung_kich_thuoc > du_lieu.Length)
                break;

            for (int chi_so = 0; chi_so < cac_muc_moi_vung - 1 && fat_vung_cac_ma.Count < fat_so_luong; chi_so++)
            {
                uint vung_ma = BitConverter.ToUInt32(du_lieu, chuc_vu + chi_so * 4);
                if (vung_ma != _trong_vung)
                    fat_vung_cac_ma.Add(vung_ma);
            }
            difat_vung = BitConverter.ToUInt32(du_lieu, chuc_vu + (cac_muc_moi_vung - 1) * 4);
        }
    }

    // TƯ DUY: Nhận các sector FAT, trả về bảng liên kết để đọc chuỗi sector.
    private static List<uint> DocFatCacMuc(byte[] du_lieu, int vung_kich_thuoc, int cac_muc_moi_vung, List<uint> fat_vung_cac_ma)
    {
        // Bước 1: Bỏ sector nằm ngoài tep và đọc các mục hợp lệ theo đúng thứ tự.
        var fat = new List<uint>(fat_vung_cac_ma.Count * cac_muc_moi_vung);
        foreach (uint vung_ma in fat_vung_cac_ma)
        {
            int chuc_vu = 512 + (int)vung_ma * vung_kich_thuoc;
            if (chuc_vu + vung_kich_thuoc > du_lieu.Length)
                continue;
            for (int chi_so = 0; chi_so < cac_muc_moi_vung; chi_so++)
                fat.Add(BitConverter.ToUInt32(du_lieu, chuc_vu + chi_so * 4));
        }
        return fat;
    }

    // TƯ DUY: Nhận thư mục và bảng FAT, trả về dữ liệu mini luong nếu có.
    private static void DocNhoLuuTru(byte[] du_lieu, List<uint> fat, byte[] thu_muc_cac_byte, int vung_kich_thuoc,
        uint dau_nho_fat_vung, out byte[]? nho_luong, out List<uint> minifat)
    {
        // Bước 1: Đọc mini FAT rồi dùng mục gốc để xác định vị trí dữ liệu nhỏ.
        nho_luong = null;
        minifat = new List<uint>();
        if (dau_nho_fat_vung != _ket_thuc_cua_chuoi && dau_nho_fat_vung != _trong_vung)
        {
            byte[] nho_fat_cac_byte = DocChuoi(du_lieu, fat, dau_nho_fat_vung, vung_kich_thuoc, int.MaxValue);
            for (int chuc_vu = 0; chuc_vu + 4 <= nho_fat_cac_byte.Length; chuc_vu += 4)
                minifat.Add(BitConverter.ToUInt32(nho_fat_cac_byte, chuc_vu));
        }

        uint goc_bat_dau = BitConverter.ToUInt32(thu_muc_cac_byte, 0x74);
        int goc_kich_thuoc = (int)Math.Min(int.MaxValue, BitConverter.ToUInt32(thu_muc_cac_byte, 0x78));
        if (goc_bat_dau != _ket_thuc_cua_chuoi && goc_bat_dau != _trong_vung && goc_kich_thuoc > 0)
            nho_luong = DocChuoi(du_lieu, fat, goc_bat_dau, vung_kich_thuoc, goc_kich_thuoc);
    }

    // TƯ DUY: Nhận thư mục và dữ liệu OLE2, trả về luồng Workbook hoặc báo lỗi.
    private static byte[] DocSoTinhMuc(byte[] du_lieu, byte[] thu_muc_cac_byte, List<uint> fat, int vung_kich_thuoc,
        byte[]? nho_luong, List<uint> minifat, int nho_vung_kich_thuoc, uint nho_nguong)
    {
        // Bước 1: Tìm mục Workbook hoặc Book và chọn cách đọc phù hợp với kích thước.
        for (int muc_do_lech = 0; muc_do_lech + 128 <= thu_muc_cac_byte.Length; muc_do_lech += 128)
        {
            ushort ten_do_dai = BitConverter.ToUInt16(thu_muc_cac_byte, muc_do_lech + 0x40);
            byte loai = thu_muc_cac_byte[muc_do_lech + 0x42];
            if (loai != 2 || ten_do_dai < 2 || ten_do_dai > 64)
                continue;

            string muc_ten = Encoding.Unicode.GetString(thu_muc_cac_byte, muc_do_lech, ten_do_dai - 2);
            if (!muc_ten.Equals("Workbook", StringComparison.OrdinalIgnoreCase)
                && !muc_ten.Equals("Book", StringComparison.OrdinalIgnoreCase))
                continue;

            uint bat_dau = BitConverter.ToUInt32(thu_muc_cac_byte, muc_do_lech + 0x74);
            long kich_thuoc = BitConverter.ToUInt32(thu_muc_cac_byte, muc_do_lech + 0x78);
            if (kich_thuoc < nho_nguong && nho_luong is not null && minifat.Count > 0)
                return DocNhoChuoi(nho_luong, minifat, bat_dau, nho_vung_kich_thuoc, (int)kich_thuoc);

            return DocChuoi(du_lieu, fat, bat_dau, vung_kich_thuoc, (int)kich_thuoc);
        }

        throw new InvalidDataException("Tệp .xls không chứa luồng dữ liệu Workbook hợp lệ.");
    }

    // TƯ DUY: Nhận các bản ghi và trả về bảng chuỗi, định dạng ô và hệ ngày của workbook.
    private static DinhDangBIFF DocBiffCacDinhDang(List<(ushort ma, byte[] du_lieu_content)> cac_ban_ghi)
    {
        // Bước 1: Đọc các bản ghi toàn cục trước khi diễn giải giá trị từng ô.
        DinhDangBIFF cac_dinh_dang = new DinhDangBIFF();
        for (int chi_so = 0; chi_so < cac_ban_ghi.Count; chi_so++)
        {
            (ushort id, byte[] du_lieu_content) = cac_ban_ghi[chi_so];
            if (id == 0x0022 && du_lieu_content.Length >= 2)
                cac_dinh_dang.Dung1904CacNgay = BitConverter.ToUInt16(du_lieu_content, 0) != 0;
            else if (id == 0x041E && du_lieu_content.Length >= 5)
            {
                int dinh_dang_ma = BitConverter.ToUInt16(du_lieu_content, 0);
                int chuc_vu = 2;
                cac_dinh_dang.TuyChinhCacDinhDang[dinh_dang_ma] = DocBiff8UnicodeChuoi16(du_lieu_content, ref chuc_vu);
            }
            else if (id == 0x00E0 && du_lieu_content.Length >= 4)
                cac_dinh_dang.OCacDinhDang.Add(BitConverter.ToUInt16(du_lieu_content, 2));
            else if (id == 0x00FC)
                cac_dinh_dang.DungChungCacChuoi = PhanTichSstVoiCacPhanTiep(cac_ban_ghi, chi_so);
        }
        return cac_dinh_dang;
    }

    // TƯ DUY: Nhận bản ghi và định dạng, trả về lưới ô của trang_tinh đầu tiên.
    private static CacOTrangTinh DocDauTrangTinh(List<(ushort ma, byte[] du_lieu_content)> cac_ban_ghi, DinhDangBIFF cac_dinh_dang)
    {
        // Bước 1: Chỉ chuyển bản ghi dữ liệu của sheet đầu cho bộ đọc ô.
        CacOTrangTinh trang_tinh = new CacOTrangTinh();
        foreach ((ushort id, byte[] du_lieu_content) in cac_ban_ghi)
        {
            if (LaTrongDauTrangTinh(trang_tinh, id, du_lieu_content))
            {
                DocOBanGhi(trang_tinh, cac_dinh_dang, id, du_lieu_content);
            }
        }
        return trang_tinh;
    }

    // TƯ DUY: Nhận bản ghi và trạng thái trang_tinh, trả về true nếu bản ghi nằm trong trang_tinh đầu.
    private static bool LaTrongDauTrangTinh(CacOTrangTinh trang_tinh, ushort id, byte[] du_lieu_content)
    {
        // Bước 1: Theo dõi độ sâu của cặp bản ghi mở và đóng trước khi đọc ô.
        if (id == 0x0809)
        {
            ushort dt = du_lieu_content.Length >= 4 ? BitConverter.ToUInt16(du_lieu_content, 2) : (ushort)0;
            trang_tinh.DoSau++;
            if (!trang_tinh.DaXong && trang_tinh.DoSau == 1 && dt == 0x0010)
                trang_tinh.TrongDauTrangTinh = true;
            return false;
        }
        if (id == 0x000A)
        {
            if (trang_tinh.TrongDauTrangTinh && trang_tinh.DoSau == 1)
            {
                trang_tinh.TrongDauTrangTinh = false;
                trang_tinh.DaXong = true;
            }
            if (trang_tinh.DoSau > 0)
                trang_tinh.DoSau--;
            return false;
        }

        return trang_tinh.TrongDauTrangTinh;
    }

    // TƯ DUY: Nhận một bản ghi ô và cập nhật lưới kết quả của trang_tinh.
    private static void DocDungChungChuoiO(CacOTrangTinh trang_tinh, DinhDangBIFF cac_dinh_dang, byte[] du_lieu_content)
    {
        // Bước 1: Đọc vị trí ô rồi lấy nội dung qua chỉ số trong bảng chuỗi.
        int r = BitConverter.ToUInt16(du_lieu_content, 0);
        int c = BitConverter.ToUInt16(du_lieu_content, 2);
        int sst_chi_so = BitConverter.ToInt32(du_lieu_content, 6);
        DatO(trang_tinh.CacGiaTri, r, c, sst_chi_so >= 0 && sst_chi_so < cac_dinh_dang.DungChungCacChuoi.Count ? cac_dinh_dang.DungChungCacChuoi[sst_chi_so] : string.Empty, ref trang_tinh.ToiDaDong, ref trang_tinh.ToiDaCot);
    }

    // TƯ DUY: Nhận một bản ghi ô và cập nhật lưới kết quả của trang_tinh.
    private static void DocVanBanO(CacOTrangTinh trang_tinh, byte[] du_lieu_content)
    {
        // Bước 1: Đọc chuỗi Unicode có sẵn trong bản ghi nhãn.
        int r = BitConverter.ToUInt16(du_lieu_content, 0);
        int c = BitConverter.ToUInt16(du_lieu_content, 2);
        int chuc_vu = 6;
        string gia_tri = DocBiff8UnicodeChuoi16(du_lieu_content, ref chuc_vu);
        DatO(trang_tinh.CacGiaTri, r, c, gia_tri, ref trang_tinh.ToiDaDong, ref trang_tinh.ToiDaCot);
    }

    // TƯ DUY: Nhận một bản ghi ô và cập nhật lưới kết quả của trang_tinh.
    private static void DocSoO(CacOTrangTinh trang_tinh, DinhDangBIFF cac_dinh_dang, byte[] du_lieu_content)
    {
        // Bước 1: Đọc số thực và hiển thị theo định dạng gốc.
        int r = BitConverter.ToUInt16(du_lieu_content, 0);
        int c = BitConverter.ToUInt16(du_lieu_content, 2);
        int xf = BitConverter.ToUInt16(du_lieu_content, 4);
        double so = BitConverter.ToDouble(du_lieu_content, 6);
        DatO(trang_tinh.CacGiaTri, r, c, DinhDangSoO(so, xf, cac_dinh_dang.OCacDinhDang, cac_dinh_dang.TuyChinhCacDinhDang, cac_dinh_dang.Dung1904CacNgay), ref trang_tinh.ToiDaDong, ref trang_tinh.ToiDaCot);
    }

    // TƯ DUY: Nhận một bản ghi ô và cập nhật lưới kết quả của trang_tinh.
    private static void DocDongGoiSoO(CacOTrangTinh trang_tinh, DinhDangBIFF cac_dinh_dang, byte[] du_lieu_content)
    {
        // Bước 1: Giải mã số nén RK trước khi áp dụng định dạng.
        int r = BitConverter.ToUInt16(du_lieu_content, 0);
        int c = BitConverter.ToUInt16(du_lieu_content, 2);
        int xf = BitConverter.ToUInt16(du_lieu_content, 4);
        double so = GiaiMaRk(BitConverter.ToUInt32(du_lieu_content, 6));
        DatO(trang_tinh.CacGiaTri, r, c, DinhDangSoO(so, xf, cac_dinh_dang.OCacDinhDang, cac_dinh_dang.TuyChinhCacDinhDang, cac_dinh_dang.Dung1904CacNgay), ref trang_tinh.ToiDaDong, ref trang_tinh.ToiDaCot);
    }

    // TƯ DUY: Nhận một bản ghi ô và cập nhật lưới kết quả của trang_tinh.
    private static void DocDongGoiSoNhom(CacOTrangTinh trang_tinh, DinhDangBIFF cac_dinh_dang, byte[] du_lieu_content)
    {
        // Bước 1: Mỗi mục số trong nhóm tương ứng với một cột kế tiếp.
        int r = BitConverter.ToUInt16(du_lieu_content, 0);
        int cot_dau = BitConverter.ToUInt16(du_lieu_content, 2);
        int rk_so_luong = (du_lieu_content.Length - 6) / 6;
        for (int i = 0; i < rk_so_luong; i++)
        {
            int do_lech = 4 + i * 6;
            int xf = BitConverter.ToUInt16(du_lieu_content, do_lech);
            double so = GiaiMaRk(BitConverter.ToUInt32(du_lieu_content, do_lech + 2));
            DatO(trang_tinh.CacGiaTri, r, cot_dau + i, DinhDangSoO(so, xf, cac_dinh_dang.OCacDinhDang, cac_dinh_dang.TuyChinhCacDinhDang, cac_dinh_dang.Dung1904CacNgay), ref trang_tinh.ToiDaDong, ref trang_tinh.ToiDaCot);
        }
    }

    // TƯ DUY: Nhận một bản ghi ô và cập nhật lưới kết quả của trang_tinh.
    private static void DocCongThucO(CacOTrangTinh trang_tinh, DinhDangBIFF cac_dinh_dang, byte[] du_lieu_content)
    {
        // Bước 1: Ghi số trực tiếp hoặc nhớ vị trí ô để nhận chuỗi kế tiếp.
        int r = BitConverter.ToUInt16(du_lieu_content, 0);
        int c = BitConverter.ToUInt16(du_lieu_content, 2);
        int xf = BitConverter.ToUInt16(du_lieu_content, 4);
        if (du_lieu_content[12] == 0xFF && du_lieu_content[13] == 0xFF)
            trang_tinh.ChoXuLyCongThucO = du_lieu_content[6] == 0 ? (r, c) : (-1, -1);
        else
        {
            double so = BitConverter.ToDouble(du_lieu_content, 6);
            DatO(trang_tinh.CacGiaTri, r, c, DinhDangSoO(so, xf, cac_dinh_dang.OCacDinhDang, cac_dinh_dang.TuyChinhCacDinhDang, cac_dinh_dang.Dung1904CacNgay), ref trang_tinh.ToiDaDong, ref trang_tinh.ToiDaCot);
        }
    }

    // TƯ DUY: Nhận một bản ghi ô và cập nhật lưới kết quả của trang_tinh.
    private static void DocCongThucVanBan(CacOTrangTinh trang_tinh, byte[] du_lieu_content)
    {
        // Bước 1: Gắn chuỗi kết quả vào ô công thức đang chờ.
        int chuc_vu = 0;
        string gia_tri = DocBiff8UnicodeChuoi16(du_lieu_content, ref chuc_vu);
        DatO(trang_tinh.CacGiaTri, trang_tinh.ChoXuLyCongThucO.dong, trang_tinh.ChoXuLyCongThucO.cot, gia_tri, ref trang_tinh.ToiDaDong, ref trang_tinh.ToiDaCot);
        trang_tinh.ChoXuLyCongThucO = (-1, -1);
    }

    // TƯ DUY: Nhận mã bản ghi và dữ liệu, chọn hàm đọc đúng loại ô.
    private static void DocOBanGhi(CacOTrangTinh trang_tinh, DinhDangBIFF cac_dinh_dang, ushort id, byte[] du_lieu_content)
    {
        // Bước 1: Kiểm tra độ dài tối thiểu trước khi đọc do_lech của từng kiểu ô.
        if (id == 0x00FD && du_lieu_content.Length >= 10)
        {
            DocDungChungChuoiO(trang_tinh, cac_dinh_dang, du_lieu_content);
        }
        else if (id == 0x0204 && du_lieu_content.Length >= 9)
        {
            DocVanBanO(trang_tinh, du_lieu_content);
        }
        else if (id == 0x0203 && du_lieu_content.Length >= 14)
        {
            DocSoO(trang_tinh, cac_dinh_dang, du_lieu_content);
        }
        else if (id == 0x027E && du_lieu_content.Length >= 10)
        {
            DocDongGoiSoO(trang_tinh, cac_dinh_dang, du_lieu_content);
        }
        else if (id == 0x00BD && du_lieu_content.Length >= 12)
        {
            DocDongGoiSoNhom(trang_tinh, cac_dinh_dang, du_lieu_content);
        }
        else
        {
            DocCongThucBanGhi(trang_tinh, cac_dinh_dang, id, du_lieu_content);
        }
    }

    // TƯ DUY: Nhận mã và dữ liệu bản ghi công thức, cập nhật giá trị trong lưới ô.
    private static void DocCongThucBanGhi(CacOTrangTinh trang_tinh, DinhDangBIFF cac_dinh_dang, ushort id, byte[] du_lieu_content)
    {
        // Bước 1: Chọn đọc công thức hoặc chuỗi kết quả nối tiếp.
        if (id == 0x0006 && du_lieu_content.Length >= 14)
        {
            DocCongThucO(trang_tinh, cac_dinh_dang, du_lieu_content);
        }
        else if (id == 0x0207 && trang_tinh.ChoXuLyCongThucO.dong >= 0)
        {
            DocCongThucVanBan(trang_tinh, du_lieu_content);
        }
    }

    // TƯ DUY: Nhận lưới ô và trả về dữ liệu theo thứ tự từng hàng.
    private static List<List<string>> TaoTrangTinhCacDong(CacOTrangTinh trang_tinh)
    {
        // Bước 1: Điền chuỗi rỗng vào ô không có dữ liệu để giữ đúng vị trí cột.
        if (trang_tinh.ToiDaDong < 0)
            return [];

        var cac_dong = new List<List<string>>(trang_tinh.ToiDaDong + 1);
        for (int r = 0; r <= trang_tinh.ToiDaDong; r++)
        {
            var dong = new List<string>(trang_tinh.ToiDaCot + 1);
            for (int c = 0; c <= trang_tinh.ToiDaCot; c++)
                dong.Add(trang_tinh.CacGiaTri.TryGetValue((r, c), out string? gia_tri) ? gia_tri : string.Empty);
            cac_dong.Add(dong);
        }
        return cac_dong;
    }

    // Giữ các bảng định dạng BIFF8 để những hàm đọc ô dùng chung.
    private sealed class DinhDangBIFF
    {
        public List<string> DungChungCacChuoi { get; set; } = new List<string>();
        public Dictionary<int, string> TuyChinhCacDinhDang { get; } = new Dictionary<int, string>();
        public List<int> OCacDinhDang { get; } = new List<int>();
        public bool Dung1904CacNgay { get; set; }
    }

    // Giữ các ô đã đọc và vị trí hiện tại khi theo dõi trang_tinh trong workbook.
    private sealed class CacOTrangTinh
    {
        public Dictionary<(int dong, int cot), string> CacGiaTri = new Dictionary<(int dong, int cot), string>();
        public int ToiDaDong = -1;
        public int ToiDaCot = -1;
        public int DoSau;
        public bool TrongDauTrangTinh;
        public bool DaXong;
        public (int dong, int cot) ChoXuLyCongThucO = (-1, -1);
    }
}
