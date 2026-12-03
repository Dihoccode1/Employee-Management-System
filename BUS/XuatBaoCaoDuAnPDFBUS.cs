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
public sealed class XuatBaoCaoDuAnPDFBUS
{
    private const float TrangChieuRong = 595f;
    private const float TrangChieuCao = 842f;
    private const float LeX = 42f;
    private const float TrenY = 795f;
    private const float DuoiLeY = 50f;

    public void XuatChiTietBangLuongDenPdf(string tep_duong_dan, BaoCaoChiTietBangLuong bao_cao)
    {
        if (string.IsNullOrWhiteSpace(tep_duong_dan)) throw new ArgumentException("Chọn đường dẫn PDF.");
        ArgumentNullException.ThrowIfNull(bao_cao);
        var (thuong, dam) = PhanGiaiUnicodeCacPhong();
        var bo_ghi = new BoTaoTaiLieuPDF(ThongTinPhongTrueType.Tai(thuong), ThongTinPhongTrueType.Tai(dam),
            TrangChieuRong, TrangChieuCao, LeX, TrenY, DuoiLeY);
        var bl = bao_cao.BangLuong;
        var van_hoa = CultureInfo.GetCultureInfo("vi-VN");
        bo_ghi.VeCanGiuaVanBan("BẢNG LƯƠNG CHI TIẾT", 16f, true, 25f);
        bo_ghi.VeDaNgatVanBan($"Bảng lương: {bl.Ma} | Kỳ: {bl.ThangLuong:00}/{bl.NamLuong} - Quý {bl.QuyLuong}");
        bo_ghi.VeDaNgatVanBan($"Nhân viên: {bl.TenNhanVien} | Mã nhân viên: {bl.MaNhanVien}");
        bo_ghi.VeDaNgatVanBan($"Chấm công tháng: {bl.MaChamCongThang} | Ngày công: {bl.NgayCong.ToString("0.##", van_hoa)}");
        bo_ghi.VeDaNgatVanBan($"Lương cơ bản: {bl.LuongCoBan.ToString("#,##0.##", van_hoa)} đ | Trạng thái: {bl.TrangThai}");
        bo_ghi.VeDaNgatVanBan(bao_cao.GhiChuNguon);
        foreach (var khoan in bao_cao.CacKhoan) bo_ghi.VeKhoanLuong(khoan, bl.Ma);
        File.WriteAllBytes(tep_duong_dan, bo_ghi.TaoPdfCacByte());
    }

    // Các báo cáo bổ sung dùng đúng nhãn/đơn vị của bảng, không gán thành ngân sách dự án.
    public void XuatBangThongKeDenPdf(string tep_duong_dan, BangThongKe bang_thong_ke)
    {
        if (string.IsNullOrWhiteSpace(tep_duong_dan)) throw new ArgumentException("Chọn đường dẫn PDF.");
        ArgumentNullException.ThrowIfNull(bang_thong_ke);
        var (thuong_duong_dan, dam_duong_dan) = PhanGiaiUnicodeCacPhong();
        var bo_ghi = new BoTaoTaiLieuPDF(ThongTinPhongTrueType.Tai(thuong_duong_dan), ThongTinPhongTrueType.Tai(dam_duong_dan),
            TrangChieuRong, TrangChieuCao, LeX, TrenY, DuoiLeY);
        bo_ghi.VeCanGiuaVanBan("BÁO CÁO THỐNG KÊ", 15f, true, 20f);
        bo_ghi.VeVanBan(bang_thong_ke.TieuDe, 12f, true, 20f);
        bo_ghi.VeVanBan($"Từ {bang_thong_ke.TuNgay:dd/MM/yyyy} đến {bang_thong_ke.DenNgay:dd/MM/yyyy} · Đơn vị: {bang_thong_ke.DonVi}", 10f, false, 18f);
        bo_ghi.VeDaNgatVanBan(bang_thong_ke.NgayCoSo);
        bo_ghi.VeBangThongKeBang(bang_thong_ke);
        File.WriteAllBytes(tep_duong_dan, bo_ghi.TaoPdfCacByte());
    }

    // TƯ DUY: Nhận đường dẫn và dữ liệu thống kê, tạo tep PDF.
    public void XuatTongHopDenPdf(string tep_duong_dan, TongHopThongKeDuAn tong_hop)
    {
        // Bước 1: Kiểm tra đầu vào và nạp phông đủ ký tự tiếng Việt.
        if (string.IsNullOrWhiteSpace(tep_duong_dan))
            throw new ArgumentException("Đường dẫn tệp PDF không được để trống.");
        ArgumentNullException.ThrowIfNull(tong_hop);

        (string thuong_duong_dan, string dam_duong_dan) = PhanGiaiUnicodeCacPhong();
        var thuong_phong = ThongTinPhongTrueType.Tai(thuong_duong_dan);
        var dam_phong = ThongTinPhongTrueType.Tai(dam_duong_dan);

        var bo_ghi = new BoTaoTaiLieuPDF(thuong_phong, dam_phong, TrangChieuRong, TrangChieuCao, LeX, TrenY, DuoiLeY);

        // Phần đầu báo cáo
        bo_ghi.VeCanGiuaVanBan("BÁO CÁO THỐNG KÊ DỰ ÁN THEO KỲ", 15f, dung_dam: true, khoang_trang_sau: 18f);
        bo_ghi.VeVanBan($"Kỳ lọc: {tong_hop.KyTieuDe}", 10.5f, dung_dam: true, khoang_trang_sau: 15f);
        bo_ghi.VeVanBan($"Tiêu chí nhóm ngân sách: {tong_hop.NganSachTieuChiTieuDe}   |   Ngày lập: {tong_hop.TaoLucLuc:dd/MM/yyyy HH:mm}", 9.5f, dung_dam: false, khoang_trang_sau: 20f);

        VeBaoCaoCacBang(bo_ghi, tong_hop);

        string? cha_thu_muc = Path.GetDirectoryName(tep_duong_dan);
        if (!string.IsNullOrWhiteSpace(cha_thu_muc))
            Directory.CreateDirectory(cha_thu_muc);

        File.WriteAllBytes(tep_duong_dan, bo_ghi.TaoPdfCacByte());
    }

    // TƯ DUY: Nhận dữ liệu thống kê và bộ vẽ, đưa ba bảng vào báo cáo.
    private static void VeBaoCaoCacBang(BoTaoTaiLieuPDF bo_ghi, TongHopThongKeDuAn tong_hop)
    {
        // Bước 1: Vẽ ngân sách, phụ cấp và thưởng theo thứ tự hiển thị.
        // Bảng 1: Thống kê tổng ngân sách dự án
        bo_ghi.VeMucBang(
            muc_tieu_de: $"1. Thống kê tổng ngân sách dự án (nhóm theo {tong_hop.NganSachTieuChiTieuDe})",
            ten_tieu_de: tong_hop.NganSachTieuChiTieuDe,
            so_luong_tieu_de: "Số dự án",
            so_tien_tieu_de: "Tổng ngân sách (VNĐ)",
            cac_dong: tong_hop.NganSachCacDong,
            tong_so_tien: tong_hop.TongNganSach);

        // Bảng 2: Thống kê phụ cấp dự án
        bo_ghi.VeMucBang(
            muc_tieu_de: "2. Thống kê phụ cấp dự án (tổng hợp từ Chi tiết dự án)",
            ten_tieu_de: "Dự án",
            so_luong_tieu_de: "Số chi tiết",
            so_tien_tieu_de: "Tổng phụ cấp (VNĐ)",
            cac_dong: tong_hop.PhuCapCacDong,
            tong_so_tien: tong_hop.TongPhuCap);

        // Bảng 3: Thống kê tiền thưởng dự án
        bo_ghi.VeMucBang(
            muc_tieu_de: "3. Thống kê tiền thưởng dự án (tổng hợp từ Chi tiết dự án)",
            ten_tieu_de: "Dự án",
            so_luong_tieu_de: "Số chi tiết",
            so_tien_tieu_de: "Tổng thưởng (VNĐ)",
            cac_dong: tong_hop.ThuongCacDong,
            tong_so_tien: tong_hop.TongThuong);
    }

    // TƯ DUY: Tìm và trả về đường dẫn phông thường, phông đậm.
    private static (string Regular, string Bold) PhanGiaiUnicodeCacPhong()
    {
        // Bước 1: Duyệt danh sách phông theo thứ tự ưu tiên trên Windows.
        string cac_phong_thu_muc = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        if (string.IsNullOrWhiteSpace(cac_phong_thu_muc))
            cac_phong_thu_muc = @"C:\Windows\Fonts";

        (string Regular, string Bold)[] cac_ung_vien =
        [
            ("tahoma.ttf", "tahomabd.ttf"),
            ("arial.ttf", "arialbd.ttf"),
            ("segoeui.ttf", "segoeuib.ttf"),
            ("times.ttf", "timesbd.ttf")
        ];

        foreach ((string thuong_ten, string dam_ten) in cac_ung_vien)
        {
            string thuong_duong_dan = Path.Combine(cac_phong_thu_muc, thuong_ten);
            if (!File.Exists(thuong_duong_dan))
                continue;

            string dam_duong_dan = Path.Combine(cac_phong_thu_muc, dam_ten);
            return (thuong_duong_dan, File.Exists(dam_duong_dan) ? dam_duong_dan : thuong_duong_dan);
        }

        throw new InvalidOperationException("Không tìm thấy font TrueType hỗ trợ tiếng Việt (Tahoma/Arial/Segoe UI) trong thư mục Font của Windows.");
    }

    // Dựng trang PDF và gắn phông cho XuatBaoCaoDuAnPDFBUS.cs.
    private sealed class BoTaoTaiLieuPDF
    {
        private readonly ThongTinPhongTrueType _thuong;
        private readonly ThongTinPhongTrueType _dam;
        private readonly float _trang_chieu_rong;
        private readonly float _trang_chieu_cao;
        private readonly float _le_x;
        private readonly float _tren_y;
        private readonly float _duoi_y;
        private readonly float _noi_dung_chieu_rong;
        private readonly List<StringBuilder> _cac_trang = [];
        private float _con_tro_y;

        // TƯ DUY: Nhận phông và kích thước để khởi tạo bộ vẽ trang.
        public BoTaoTaiLieuPDF(
            ThongTinPhongTrueType thuong,
            ThongTinPhongTrueType dam,
            float trang_chieu_rong,
            float trang_chieu_cao,
            float le_x,
            float tren_y,
            float duoi_y)
        {
            // Bước 1: Giữ thông số trình bày trước khi tạo trang đầu.
            _thuong = thuong;
            _dam = dam;
            _trang_chieu_rong = trang_chieu_rong;
            _trang_chieu_cao = trang_chieu_cao;
            _le_x = le_x;
            _tren_y = tren_y;
            _duoi_y = duoi_y;
            _noi_dung_chieu_rong = trang_chieu_rong - (le_x * 2);
            ThemMoiTrang();
        }

        private StringBuilder HienTaiLuong => _cac_trang[^1];

        // TƯ DUY: Tạo trang và đặt lại vị trí ghi đầu trang.
        private void ThemMoiTrang()
        {
            // Bước 1: Mỗi trang có luồng lệnh vẽ riêng.
            _cac_trang.Add(new StringBuilder());
            _con_tro_y = _tren_y;
        }

        // TƯ DUY: Nhận chiều cao cần dùng và thêm trang nếu thiếu chỗ.
        private void DamBaoKhoangTrang(float can_thiet_chieu_cao)
        {
            // Bước 1: So sánh với lề cuối trang trước khi ghi nội dung.
            if (_con_tro_y - can_thiet_chieu_cao < _duoi_y)
                ThemMoiTrang();
        }

        // TƯ DUY: Nhận chuỗi và cỡ chữ để vẽ ở giữa trang.
        public void VeCanGiuaVanBan(string van_ban, float phong_kich_thuoc, bool dung_dam, float khoang_trang_sau)
        {
            // Bước 1: Đo độ rộng nội dung để tính tọa độ bắt đầu.
            DamBaoKhoangTrang(khoang_trang_sau + 6f);
            ThongTinPhongTrueType phong = dung_dam ? _dam : _thuong;
            float chieu_rong = phong.DoChieuRong(van_ban, phong_kich_thuoc);
            float x = Math.Max(_le_x, (_trang_chieu_rong - chieu_rong) / 2f);
            XuatVanBan(x, _con_tro_y, van_ban, phong_kich_thuoc, dung_dam);
            _con_tro_y -= khoang_trang_sau;
        }

        // TƯ DUY: Nhận văn bản, cỡ chữ và khoảng cách để vẽ dòng.
        public void VeVanBan(string van_ban, float phong_kich_thuoc, bool dung_dam, float khoang_trang_sau)
        {
            // Bước 1: Giữ lề trái rồi dịch vị trí xuống sau khi ghi.
            DamBaoKhoangTrang(khoang_trang_sau + 6f);
            XuatVanBan(_le_x, _con_tro_y, van_ban, phong_kich_thuoc, dung_dam);
            _con_tro_y -= khoang_trang_sau;
        }

        // TƯ DUY: Nhận tiêu đề, các dòng và tổng để vẽ một bảng.
        public void VeDaNgatVanBan(string van_ban)
        {
            string dong = "";
            foreach (string tu in van_ban.Split(' '))
            {
                string ung_vien = string.IsNullOrEmpty(dong) ? tu : dong + " " + tu;
                if (_thuong.DoChieuRong(ung_vien, 9f) > _noi_dung_chieu_rong && dong.Length > 0)
                {
                    VeVanBan(dong, 9f, false, 14f);
                    dong = tu;
                }
                else dong = ung_vien;
            }
            if (dong.Length > 0) VeVanBan(dong, 9f, false, 20f);
        }

        // Giữ toàn bộ dòng giải thích, kể cả nhiều dự án và lý do dài nhiều trang.
        public void VeKhoanLuong(DongBaoCaoLuong khoan, string ma_bang_luong)
        {
            const float co_chu = 9.5f, cao_dong = 12.5f, cao_tieu_de = 20f;
            var cac_dong = new List<string>();
            foreach (string doan in khoan.NoiDung.Replace("\r\n", "\n").Split('\n'))
            {
                string dong = "";
                // Ngắt theo ký tự khi một mã/từ quá dài; không cắt bỏ phần cuối.
                foreach (char ky_tu in doan)
                {
                    if (_thuong.DoChieuRong(dong + ky_tu, co_chu) > _noi_dung_chieu_rong - 16 && dong.Length > 0)
                    {
                        int cach = dong.LastIndexOf(' ');
                        if (cach > 0) { cac_dong.Add(dong[..cach]); dong = dong[(cach + 1)..]; }
                        else { cac_dong.Add(dong); dong = ""; }
                    }
                    dong += ky_tu;
                }
                cac_dong.Add(dong);
            }
            float can_cao = cao_tieu_de + 11f + cac_dong.Count * cao_dong + 6f;
            // Một khoản dài hơn cả trang bắt đầu ngay ở chỗ còn trống, tránh trang đầu rỗng.
            if (can_cao <= _tren_y - _duoi_y) DamBaoKhoangTrang(can_cao);
            void VeTieuDe(bool tiep)
            {
                string ten = khoan.TenKhoan + (tiep ? $" (tiếp - {ma_bang_luong})" : "");
                string tien = khoan.SoTien.ToString("#,##0.##", CultureInfo.GetCultureInfo("vi-VN")) + " đ";
                float rong_tien = _dam.DoChieuRong(tien, 10f);
                VeDongMauNen(_con_tro_y - cao_tieu_de, cao_tieu_de, true);
                XuatVanBan(_le_x + 6, _con_tro_y - 14, ten, 10f, true);
                XuatVanBan(_le_x + _noi_dung_chieu_rong - rong_tien - 6, _con_tro_y - 14, tien, 10f, true);
                _con_tro_y -= cao_tieu_de + 11f;
            }
            // Luôn giữ tiêu đề và ít nhất một dòng nội dung trên cùng trang.
            DamBaoKhoangTrang(cao_tieu_de + cao_dong * 2);
            VeTieuDe(false);
            for (int i = 0; i < cac_dong.Count; i++)
            {
                // Giữ các dòng của cùng một dự án/chứng từ trên cùng trang nếu đủ chỗ.
                int so_dong_nhom = 1;
                if (i == 0 || cac_dong[i - 1].Length == 0)
                    while (i + so_dong_nhom < cac_dong.Count && cac_dong[i + so_dong_nhom].Length > 0) so_dong_nhom++;
                float cao_nhom = so_dong_nhom * cao_dong;
                bool can_chuyen_nhom = cao_nhom <= _tren_y - _duoi_y - cao_tieu_de - 11f && _con_tro_y - cao_nhom < _duoi_y;
                if (_con_tro_y - cao_dong < _duoi_y || can_chuyen_nhom)
                {
                    ThemMoiTrang();
                    VeTieuDe(true);
                }
                XuatVanBan(_le_x + 8, _con_tro_y, cac_dong[i], co_chu, false);
                _con_tro_y -= cao_dong;
            }
            _con_tro_y -= 6f;
        }

        public void VeBangThongKeBang(BangThongKe bang_thong_ke)
        {
            const float dong_chieu_cao = 24f;
            float[] cac_chieu_rong = [150f, (_noi_dung_chieu_rong - 150) / 3, (_noi_dung_chieu_rong - 150) / 3, (_noi_dung_chieu_rong - 150) / 3];
            string[] cac_tieu_de = [bang_thong_ke.NhomTieuDe, .. bang_thong_ke.CacCot];
            DamBaoKhoangTrang(dong_chieu_cao * 3);
            VeBangTieuDe(cac_chieu_rong, cac_tieu_de, dong_chieu_cao);
            foreach (var dong in bang_thong_ke.CacDong)
            {
                if (_con_tro_y - dong_chieu_cao < _duoi_y)
                {
                    ThemMoiTrang();
                    VeBangTieuDe(cac_chieu_rong, cac_tieu_de, dong_chieu_cao);
                }
                VeBangDong(cac_chieu_rong, [dong.Nhan, .. dong.CacGiaTri.Select(gia_tri => gia_tri.ToString(bang_thong_ke.SoDinhDang, CultureInfo.InvariantCulture))], dong_chieu_cao, false, false);
            }
            if (_con_tro_y - dong_chieu_cao < _duoi_y) { ThemMoiTrang(); VeBangTieuDe(cac_chieu_rong, cac_tieu_de, dong_chieu_cao); }
            VeBangDong(cac_chieu_rong, ["TỔNG CỘNG", .. bang_thong_ke.KhoangCacTong.Select(gia_tri => gia_tri.ToString(bang_thong_ke.SoDinhDang, CultureInfo.InvariantCulture))], dong_chieu_cao, true, true);
        }

        public void VeMucBang(
            string muc_tieu_de,
            string ten_tieu_de,
            string so_luong_tieu_de,
            string so_tien_tieu_de,
            IReadOnlyList<DongThongKeDuAn> cac_dong,
            decimal tong_so_tien)
        {
            // Bước 1: Đặt độ rộng cột và giữ chỗ cho tiêu đề trước khi vẽ.
            const float dong_chieu_cao = 20f;
            float[] cot_cac_chieu_rong = [42f, 240f, 100f, _noi_dung_chieu_rong - 382f];

            DamBaoKhoangTrang(dong_chieu_cao * 3 + 22f);
            XuatVanBan(_le_x, _con_tro_y, muc_tieu_de, 11f, dung_dam: true);
            _con_tro_y -= 14f;

            VeBangTieuDe(cot_cac_chieu_rong, ["STT", ten_tieu_de, so_luong_tieu_de, so_tien_tieu_de], dong_chieu_cao);

            VeMucCacDong(cac_dong, cot_cac_chieu_rong, dong_chieu_cao, ten_tieu_de, so_luong_tieu_de, so_tien_tieu_de);

            VeMucTong(cac_dong, cot_cac_chieu_rong, dong_chieu_cao, tong_so_tien);
        }

        // TƯ DUY: Nhận tiêu đề cột và vẽ hàng đầu bảng.

        // TƯ DUY: Nhận dữ liệu và tổng tiền để vẽ dòng tổng cuối bảng.
        private void VeMucTong(IReadOnlyList<DongThongKeDuAn> cac_dong, float[] cot_cac_chieu_rong,
            float dong_chieu_cao, decimal tong_so_tien)
        {
            // Bước 1: Cộng số bản ghi rồi vẽ dòng nổi bật.
            DamBaoKhoangTrang(dong_chieu_cao + 10f);
            int tong_so = 0;
            foreach (DongThongKeDuAn dong in cac_dong)
                tong_so += dong.MucSoLuong;

            VeBangDong(
                cot_cac_chieu_rong,
                ["", "TỔNG CỘNG", tong_so.ToString("N0", CultureInfo.InvariantCulture), tong_so_tien.ToString("N0", CultureInfo.InvariantCulture)],
                dong_chieu_cao,
                dam_dong: true,
                dien_xam: true);

            _con_tro_y -= 16f;
        }


        // TƯ DUY: Nhận vị trí dòng và tô nền khi cần.
        private void VeDongMauNen(float duoi_y, float dong_chieu_cao, bool dien_xam)
        {
            // Bước 1: Chỉ tô màu nền nếu dòng được đánh dấu nổi bật.
            if (dien_xam)
            {
                HienTaiLuong.AppendFormat(
                    CultureInfo.InvariantCulture,
                    "0.93 0.95 0.97 rg {0:0.##} {1:0.##} {2:0.##} {3:0.##} re f 0 0 0 rg\n",
                    _le_x, duoi_y, _noi_dung_chieu_rong, dong_chieu_cao);
            }
        }


        // TƯ DUY: Nhận dòng thống kê và số thứ tự, vẽ một dòng dữ liệu đúng định dạng.
        private void VeMucDuLieuDong(DongThongKeDuAn dong, int dong_so, float[] cot_cac_chieu_rong, float dong_chieu_cao)
        {
            // Bước 1: Định dạng số lượng và số tiền theo định dạng bảng.
            VeBangDong(
                cot_cac_chieu_rong,
                [
                    dong_so.ToString(CultureInfo.InvariantCulture),
                    dong.NhomTen,
                    dong.MucSoLuong.ToString("N0", CultureInfo.InvariantCulture),
                    dong.SoTien.ToString("N0", CultureInfo.InvariantCulture)
                ],
                dong_chieu_cao,
                dam_dong: false,
                dien_xam: false);
        }

        // TƯ DUY: Nhận tiêu đề cột và vẽ hàng đầu bảng.
        private void VeBangTieuDe(float[] cot_cac_chieu_rong, string[] cac_tieu_de, float dong_chieu_cao)
        {
            // Bước 1: Dùng chữ đậm và nền xám cho hàng tiêu đề.
            // Bước 1: Dùng chữ đậm và nền xám cho hàng tiêu đề.
            VeBangDong(cot_cac_chieu_rong, cac_tieu_de, dong_chieu_cao, dam_dong: true, dien_xam: true);
        }

        // TƯ DUY: Nhận các ô và kiểu trình bày để vẽ một hàng.
        private void VeBangDong(float[] cot_cac_chieu_rong, string[] cac_o, float dong_chieu_cao, bool dam_dong, bool dien_xam)
        {
            // Bước 1: Vẽ nền nếu cần rồi căn nội dung bên trong đường viền.
            float duoi_y = _con_tro_y - dong_chieu_cao;
            float x = _le_x;

            VeDongMauNen(duoi_y, dong_chieu_cao, dien_xam);

            HienTaiLuong.Append("0.55 w 0.35 0.38 0.42 RG ");
            for (int c = 0; c < cot_cac_chieu_rong.Length; c++)
            {
                float w = cot_cac_chieu_rong[c];
                HienTaiLuong.AppendFormat(
                    CultureInfo.InvariantCulture,
                    "{0:0.##} {1:0.##} {2:0.##} {3:0.##} re S\n",
                    x, duoi_y, w, dong_chieu_cao);

                ThongTinPhongTrueType phong = dam_dong ? _dam : _thuong;
                VeOVanBan(cac_o[c], c, x, duoi_y, w, phong, dam_dong);

                x += w;
            }
            HienTaiLuong.Append("0 0 0 RG\n");
            _con_tro_y = duoi_y;
        }

        // TƯ DUY: Nhận chuỗi, phông và độ rộng, trả về chuỗi vừa với ô.
        private static string CatVanBanDenChieuRong(string van_ban, ThongTinPhongTrueType phong, float phong_kich_thuoc, float toi_da_chieu_rong)
        {
            // Bước 1: Đo nội dung và cắt bớt nếu vượt chiều rộng cho phép.
            if (string.IsNullOrEmpty(van_ban))
                return string.Empty;

            if (phong.DoChieuRong(van_ban, phong_kich_thuoc) <= toi_da_chieu_rong)
                return van_ban;

            string dau_ba_cham = "...";
            for (int do_dai = van_ban.Length - 1; do_dai > 0; do_dai--)
            {
                string ung_vien = van_ban[..do_dai] + dau_ba_cham;
                if (phong.DoChieuRong(ung_vien, phong_kich_thuoc) <= toi_da_chieu_rong)
                    return ung_vien;
            }
            return dau_ba_cham;
        }

        // TƯ DUY: Nhận tọa độ và chuỗi để ghi lệnh vẽ chữ vào PDF.
        private void XuatVanBan(float x, float y, string van_ban, float phong_kich_thuoc, bool dung_dam)
        {
            // Bước 1: Đổi chuỗi thành mã glyph phù hợp với phông.
            ThongTinPhongTrueType phong = dung_dam ? _dam : _thuong;
            string phong_bi_danh = dung_dam ? "F2" : "F1";
            string he_16_cac_ma_glyph = phong.MaHoaVanBanAsHe16KyTuGlyphCacMa(van_ban);

            HienTaiLuong.AppendFormat(
                CultureInfo.InvariantCulture,
                "BT /{0} {1:0.##} Tf {2:0.##} {3:0.##} Td <{4}> Tj ET\n",
                phong_bi_danh, phong_kich_thuoc, x, y, he_16_cac_ma_glyph);
        }

        // TƯ DUY: Trả về nội dung PDF hoàn chỉnh dưới dạng byte.
        public byte[] TaoPdfCacByte()
        {
            // Bố trí số đối tượng PDF cố định để mọi tham chiếu chéo chính xác:
            // 1: Catalog, 2: Pages
            // 3..7: Regular Font (/F1) [Type0, CIDFont, FontDescriptor, FontFile2, ToUnicode]
            // 8..12: Bold Font (/F2) [Type0, CIDFont, FontDescriptor, FontFile2, ToUnicode]
            // Từ 13 trở đi: mỗi trang gồm [Page doi_tuong, Content luong doi_tuong]
            // Bước 1: Đăng ký các đối tượng phông và trang trước khi ghi bảng tra cứu.
            var cac_doi_tuong = new Dictionary<int, byte[]>();

            ThemPhongCacDoiTuong(cac_doi_tuong, _thuong, loai_0_ma: 3, cid_ma: 4, giam_dan_ma: 5, luong_ma: 6, den_unicode_ma: 7);
            ThemPhongCacDoiTuong(cac_doi_tuong, _dam, loai_0_ma: 8, cid_ma: 9, giam_dan_ma: 10, luong_ma: 11, den_unicode_ma: 12);

            List<int> trang_cac_ma = ThemTrangCacDoiTuong(cac_doi_tuong);
            int tong_cac_doi_tuong = 12 + 2 * trang_cac_ma.Count;

            string cac_con = string.Join(" ", trang_cac_ma.ConvertAll(id => $"{id} 0 R"));
            cac_doi_tuong[1] = Encoding.ASCII.GetBytes("<< /Type /Catalog /Pages 2 0 R >>");
            cac_doi_tuong[2] = Encoding.ASCII.GetBytes($"<< /Type /Pages /Count {trang_cac_ma.Count} /Kids [{cac_con}] >>");

            return GhiPdfTep(cac_doi_tuong, tong_cac_doi_tuong);
        }

        // TƯ DUY: Nhận phông và Ma các đối tượng cần thiết để gắn phông vào PDF.
        private static void ThemPhongCacDoiTuong(
            Dictionary<int, byte[]> cac_doi_tuong,
            ThongTinPhongTrueType phong,
            int loai_0_ma,
            int cid_ma,
            int giam_dan_ma,
            int luong_ma,
            int den_unicode_ma)
        {
            // Bước 1: Nén byte phông trước khi khai báo mô tả và bảng ký tự.
            byte[] da_nen_phong = NenZlib(phong.GocPhongCacByte);
            cac_doi_tuong[luong_ma] = TaoLuongDoiTuong(
                $"<< /Length {da_nen_phong.Length} /Length1 {phong.GocPhongCacByte.Length} /Filter /FlateDecode >>",
                da_nen_phong);

            string co_ban_phong_ten = phong.PdfPhongTen;
            cac_doi_tuong[giam_dan_ma] = Encoding.ASCII.GetBytes(
                $"<< /Type /FontDescriptor /FontName /{co_ban_phong_ten} /Flags 32 " +
                $"/FontBBox [-500 -300 1200 1000] /ItalicAngle 0 " +
                $"/Ascent {phong.DoVuonLen} /Descent {phong.DoHaXuong} /CapHeight {phong.DoVuonLen} /StemV 80 " +
                $"/FontFile2 {luong_ma} 0 R >>");

            ThemPhongKyTuCacAnhXa(cac_doi_tuong, phong, co_ban_phong_ten, loai_0_ma, cid_ma, giam_dan_ma, den_unicode_ma);
        }

        // TƯ DUY: Nhận dữ liệu bảng và vẽ các dòng chi tiết ngang qua nhiều trang.
        private void VeMucCacDong(IReadOnlyList<DongThongKeDuAn> cac_dong, float[] cot_cac_chieu_rong,
            float dong_chieu_cao, string ten_tieu_de, string so_luong_tieu_de, string so_tien_tieu_de)
        {
            // Bước 1: Khi sang trang mới, lặp lại tiêu đề trước khi vẽ dòng.
            if (cac_dong.Count == 0)
            {
                DamBaoKhoangTrang(dong_chieu_cao);
                VeBangDong(cot_cac_chieu_rong, ["-", "Không có dữ liệu trong kỳ lọc này", "0", "0"], dong_chieu_cao, dam_dong: false, dien_xam: false);
            }
            else
            {
                for (int i = 0; i < cac_dong.Count; i++)
                {
                    if (_con_tro_y - dong_chieu_cao < _duoi_y)
                    {
                        ThemMoiTrang();
                        VeBangTieuDe(cot_cac_chieu_rong, ["STT", ten_tieu_de, so_luong_tieu_de, so_tien_tieu_de], dong_chieu_cao);
                    }

                    VeMucDuLieuDong(cac_dong[i], i + 1, cot_cac_chieu_rong, dong_chieu_cao);
                }
            }
        }

        // TƯ DUY: Nhận nội dung và vị trí ô, vẽ chữ theo cách căn của cột.
        private void VeOVanBan(string o, int cot, float trai, float duoi, float chieu_rong,
            ThongTinPhongTrueType phong, bool dam_dong)
        {
            // Bước 1: Cắt nội dung nếu quá rộng và căn lề cho các cột số.
            string da_cat = CatVanBanDenChieuRong(o, phong, 9f, chieu_rong - 8f);
            float van_ban_y = duoi + 6.5f;

            if (cot >= 2)
            {
                float tw = phong.DoChieuRong(da_cat, 9f);
                XuatVanBan(trai + chieu_rong - 4f - tw, van_ban_y, da_cat, 9f, dam_dong);
            }
            else
            {
                XuatVanBan(trai + 4f, van_ban_y, da_cat, 9f, dam_dong);
            }
        }

        // TƯ DUY: Nhận bảng đối tượng PDF, thêm từng trang và trả về danh sách Ma trang.
        private List<int> ThemTrangCacDoiTuong(Dictionary<int, byte[]> cac_doi_tuong)
        {
            // Bước 1: Mỗi trang sử dụng một đối tượng mô tả và một luồng nội dung.
            var trang_cac_ma = new List<int>(_cac_trang.Count);
            int ma_tiep_theo = 13;
            for (int i = 0; i < _cac_trang.Count; i++)
            {
                int trang_ma = ma_tiep_theo++;
                int noi_dung_ma = ma_tiep_theo++;
                trang_cac_ma.Add(trang_ma);

                VeTrangSo(i);

                byte[] da_nen_noi_dung = NenZlib(Encoding.ASCII.GetBytes(_cac_trang[i].ToString()));
                cac_doi_tuong[noi_dung_ma] = TaoLuongDoiTuong($"<< /Length {da_nen_noi_dung.Length} /Filter /FlateDecode >>", da_nen_noi_dung);

                cac_doi_tuong[trang_ma] = Encoding.ASCII.GetBytes(
                    $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {_trang_chieu_rong.ToString(CultureInfo.InvariantCulture)} {_trang_chieu_cao.ToString(CultureInfo.InvariantCulture)}] " +
                    $"/Resources << /Font << /F1 3 0 R /F2 8 0 R >> >> /Contents {noi_dung_ma} 0 R >>");
            }
            return trang_cac_ma;
        }

        // TƯ DUY: Nhận vị trí trang và vẽ số trang ở giữa chân trang.
        private void VeTrangSo(int trang_chi_so)
        {
            // Bước 1: Đo chuỗi số trang để đặt nó vào chính giữa.
            // Thêm số trang ở chân trang
            string chan_trang = $"Trang {trang_chi_so + 1}/{_cac_trang.Count}";
            float fw = _thuong.DoChieuRong(chan_trang, 8.5f);
            _cac_trang[trang_chi_so].AppendFormat(
                CultureInfo.InvariantCulture,
                "BT /F1 8.5 Tf {0:0.##} 24 Td <{1}> Tj ET\n",
                (_trang_chieu_rong - fw) / 2f,
                _thuong.MaHoaVanBanAsHe16KyTuGlyphCacMa(chan_trang));
        }

        // TƯ DUY: Nhận các đối tượng PDF và trả về nội dung hoàn chỉnh dưới dạng byte.
        private static byte[] GhiPdfTep(Dictionary<int, byte[]> cac_doi_tuong, int tong_cac_doi_tuong)
        {
            // Bước 1: Ghi phiên bản PDF, sau đó lưu vị trí byte của từng đối tượng.
            using var ms = new MemoryStream();
            GhiAscii(ms, "%PDF-1.4\n%\xE2\xE3\xCF\xD3\n");
            long[] cac_do_lech = new long[tong_cac_doi_tuong + 1];

            for (int id = 1; id <= tong_cac_doi_tuong; id++)
            {
                cac_do_lech[id] = ms.Position;
                GhiAscii(ms, $"{id} 0 obj\n");
                byte[] noi_dung = cac_doi_tuong[id];
                ms.Write(noi_dung, 0, noi_dung.Length);
                GhiAscii(ms, "\nendobj\n");
            }

            // Bước 2: Đưa vị trí byte vào bảng tra cứu ở cuối file.
            GhiCheoThamChieu(ms, tong_cac_doi_tuong, cac_do_lech);
            return ms.ToArray();
        }

        // TƯ DUY: Nhận vị trí của các đối tượng và ghi bảng tra cứu cùng phần kết thúc PDF.
        private static void GhiCheoThamChieu(MemoryStream ms, int tong_cac_doi_tuong, long[] cac_do_lech)
        {
            // Bước 1: Ghi từng do_lech với độ rộng cố định để trình đọc tìm được đối tượng.
            long tham_chieu_cheo_do_lech = ms.Position;
            GhiAscii(ms, $"xref\n0 {tong_cac_doi_tuong + 1}\n");
            GhiAscii(ms, "0000000000 65535 f \n");
            for (int id = 1; id <= tong_cac_doi_tuong; id++)
                GhiAscii(ms, $"{cac_do_lech[id]:D10} 00000 n \n");

            GhiAscii(ms, $"trailer\n<< /Size {tong_cac_doi_tuong + 1} /Root 1 0 R >>\nstartxref\n{tham_chieu_cheo_do_lech}\n%%EOF\n");
        }

        // TƯ DUY: Nhận chuỗi lệnh PDF và ghi byte ASCII vào luồng kết quả.
        private static void GhiAscii(MemoryStream luong, string gia_tri)
        {
            // Bước 1: Dùng ASCII cho cú pháp PDF và ghi toàn bộ mảng byte.
            byte[] cac_byte = Encoding.ASCII.GetBytes(gia_tri);
            luong.Write(cac_byte, 0, cac_byte.Length);
        }

        // TƯ DUY: Nhận phông chữ và Ma đối tượng, tạo các bảng ký tự của phông.
        private static void ThemPhongKyTuCacAnhXa(Dictionary<int, byte[]> cac_doi_tuong, ThongTinPhongTrueType phong,
            string co_ban_phong_ten, int loai_0_ma, int cid_ma, int giam_dan_ma, int den_unicode_ma)
        {
            // Bước 1: Gắn độ rộng, bảng Unicode và tham chiếu chéo để ký tự hiển thị đúng.
            string cac_chieu_rong = phong.TaoCacChieuRongMang();
            cac_doi_tuong[cid_ma] = Encoding.ASCII.GetBytes(
                $"<< /Type /Font /Subtype /CIDFontType2 /BaseFont /{co_ban_phong_ten} " +
                $"/CIDSystemInfo << /Registry (Adobe) /Ordering (Identity) /Supplement 0 >> " +
                $"/FontDescriptor {giam_dan_ma} 0 R /DW 600 /W [{cac_chieu_rong}] /CIDToGIDMap /Identity >>");

            byte[] ban_do_ky_tu_cac_byte = NenZlib(Encoding.ASCII.GetBytes(phong.TaoDenUnicodeCAnhXa()));
            cac_doi_tuong[den_unicode_ma] = TaoLuongDoiTuong($"<< /Length {ban_do_ky_tu_cac_byte.Length} /Filter /FlateDecode >>", ban_do_ky_tu_cac_byte);

            cac_doi_tuong[loai_0_ma] = Encoding.ASCII.GetBytes(
                $"<< /Type /Font /Subtype /Type0 /BaseFont /{co_ban_phong_ten} " +
                $"/Encoding /Identity-H /DescendantFonts [{cid_ma} 0 R] /ToUnicode {den_unicode_ma} 0 R >>");
        }

        // TƯ DUY: Nhận mô tả và nội dung, trả về đối tượng luồng PDF.
        private static byte[] TaoLuongDoiTuong(string tu_dien_tieu_de, byte[] du_lieu_content)
        {
            // Bước 1: Ghi cú pháp bao quanh phần byte của luồng.
            using var ms = new MemoryStream();
            byte[] dau = Encoding.ASCII.GetBytes(tu_dien_tieu_de + "\nstream\n");
            byte[] duoi = Encoding.ASCII.GetBytes("\nendstream");
            ms.Write(dau, 0, dau.Length);
            ms.Write(du_lieu_content, 0, du_lieu_content.Length);
            ms.Write(duoi, 0, duoi.Length);
            return ms.ToArray();
        }

        // TƯ DUY: Nhận dữ liệu và trả về luồng đã nén Zlib.
        private static byte[] NenZlib(byte[] du_lieu)
        {
            // Bước 1: Nén toàn bộ dữ liệu bằng kiểu nén khai báo trong PDF.
            using var ket_qua = new MemoryStream();
            using (var zlib = new ZLibStream(ket_qua, CompressionLevel.Optimal, leaveOpen: true))
                zlib.Write(du_lieu, 0, du_lieu.Length);
            return ket_qua.ToArray();
        }
    }

    // Đọc phông TrueType và cung cấp kích thước, mã ky_tu_glyph cho bộ vẽ PDF.
    private sealed class ThongTinPhongTrueType
    {
        public required byte[] GocPhongCacByte { get; init; }
        public required string PdfPhongTen { get; init; }
        public required int CacDonViMoiEm { get; init; }
        public required int DoVuonLen { get; init; }
        public required int DoHaXuong { get; init; }
        public required ushort[] DoTienCacChieuRong { get; init; }
        public required Dictionary<char, ushort> KyTuDenKyTuGlyph { get; init; }

        private readonly Dictionary<ushort, char> _da_dung_ky_tu_glyph_unicode = new() { [0] = '\0' };

        // TƯ DUY: Nhận đường dẫn phông TrueType và trả về thông tin cần để vẽ chữ.
        public static ThongTinPhongTrueType Tai(string phong_duong_dan)
        {
            // Bước 1: Đọc vị trí các bảng và kích thước ký tự từ tệp phông.
            byte[] du_lieu = File.ReadAllBytes(phong_duong_dan);
            var cac_bang = DocBangCacDoLech(du_lieu);

            (int cac_don_vi_moi_em, int do_vuon_len, int do_ha_xuong, int so_chi_so_ngang) = DocPhongCacChiSo(du_lieu, cac_bang);

            int maxp = cac_bang["maxp"];
            int so_cac_ky_tu_glyph = DocUNguyen16(du_lieu, maxp + 4);

            ushort[] do_tien_cac_chieu_rong = DocDoTienCacChieuRong(du_lieu, cac_bang["hmtx"], so_cac_ky_tu_glyph, so_chi_so_ngang);

            Dictionary<char, ushort> ky_tu_den_ky_tu_glyph = PhanTichUnicodeBanDoKyTu(du_lieu, cac_bang["cmap"]);
            string an_toan_ten = TaoPhongTen(phong_duong_dan);

            return new ThongTinPhongTrueType
            {
                GocPhongCacByte = du_lieu,
                PdfPhongTen = an_toan_ten,
                CacDonViMoiEm = cac_don_vi_moi_em,
                DoVuonLen = do_vuon_len,
                DoHaXuong = do_ha_xuong,
                DoTienCacChieuRong = do_tien_cac_chieu_rong,
                KyTuDenKyTuGlyph = ky_tu_den_ky_tu_glyph
            };
        }

        // TƯ DUY: Nhận chuỗi và cỡ chữ, trả về độ rộng khi vẽ.
        public float DoChieuRong(string van_ban, float phong_kich_thuoc)
        {
            // Bước 1: Cộng độ rộng của từng ky_tu_glyph ở cỡ chữ đã chọn.
            float tong = 0f;
            foreach (char ch in van_ban)
            {
                ushort ma_glyph = PhanGiaiKyTuGlyph(ch);
                float don_vi_w = ma_glyph < DoTienCacChieuRong.Length
                    ? DoTienCacChieuRong[ma_glyph] * 1000f / CacDonViMoiEm
                    : 500f;
                tong += don_vi_w * phong_kich_thuoc / 1000f;
            }
            return tong;
        }

        // TƯ DUY: Nhận chuỗi và trả về mã ky_tu_glyph dạng thập lục phân.
        public string MaHoaVanBanAsHe16KyTuGlyphCacMa(string van_ban)
        {
            // Bước 1: Ghi các ky_tu_glyph đã dùng để hỗ trợ ánh xạ lại sang Unicode.
            var sb = new StringBuilder(van_ban.Length * 4);
            foreach (char ch in van_ban)
            {
                ushort ma_glyph = PhanGiaiKyTuGlyph(ch);
                _da_dung_ky_tu_glyph_unicode.TryAdd(ma_glyph, ch);
                sb.AppendFormat(CultureInfo.InvariantCulture, "{0:X4}", ma_glyph);
            }
            return sb.ToString();
        }

        // TƯ DUY: Trả về danh sách độ rộng của các ky_tu_glyph dùng trong PDF.
        public string TaoCacChieuRongMang()
        {
            // Bước 1: Giữ thứ tự mã ky_tu_glyph để trình đọc tra đúng độ rộng.
            var sb = new StringBuilder();
            var da_sap_xep_cac_ma_glyph = new List<ushort>(_da_dung_ky_tu_glyph_unicode.Keys);
            da_sap_xep_cac_ma_glyph.Sort();
            foreach (ushort ma_glyph in da_sap_xep_cac_ma_glyph)
            {
                int w = ma_glyph < DoTienCacChieuRong.Length
                    ? TiLeChiTieu(DoTienCacChieuRong[ma_glyph], CacDonViMoiEm)
                    : 500;
                sb.AppendFormat(CultureInfo.InvariantCulture, "{0} [{1}] ", ma_glyph, w);
            }
            return sb.ToString();
        }

        // TƯ DUY: Trả về bảng quy đổi từ mã ky_tu_glyph sang ký tự Unicode.
        public string TaoDenUnicodeCAnhXa()
        {
            // Bước 1: Gom các ký tự đã xuất rồi chia thành khối ánh xạ.
            var cac_cap = new List<(ushort Gid, char Unicode)>();
            foreach (KeyValuePair<ushort, char> cap_khoa_gia_tri in _da_dung_ky_tu_glyph_unicode)
            {
                if (cap_khoa_gia_tri.Key != 0 && cap_khoa_gia_tri.Value != '\0')
                    cac_cap.Add((cap_khoa_gia_tri.Key, cap_khoa_gia_tri.Value));
            }
            cac_cap.Sort((a, b) => a.Gid.CompareTo(b.Gid));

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

            GhiUnicodeCacCap(sb, cac_cap);

            sb.AppendLine("endcmap");
            sb.AppendLine("CMapName currentdict /CMap defineresource pop");
            sb.AppendLine("end");
            sb.AppendLine("end");
            return sb.ToString();
        }

        // TƯ DUY: Nhận ký tự và trả về mã ky_tu_glyph trong phông.
        private ushort PhanGiaiKyTuGlyph(char ch)
        {
            // Bước 1: Tìm ký tự trong cmap và dùng giá trị dự phòng nếu thiếu.
            if (KyTuDenKyTuGlyph.TryGetValue(ch, out ushort ma_glyph))
                return ma_glyph;
            if (KyTuDenKyTuGlyph.TryGetValue('?', out ushort du_phong))
                return du_phong;
            return 0;
        }

        // TƯ DUY: Nhận dữ liệu phông, trả về vị trí các bảng theo tên.
        private static Dictionary<string, int> DocBangCacDoLech(byte[] du_lieu)
        {
            // Bước 1: Đọc mục thư mục bảng theo đúng thứ tự trong tệp.
            int so_cac_bang = DocUNguyen16(du_lieu, 4);
            var anh_xa = new Dictionary<string, int>(so_cac_bang, StringComparer.Ordinal);
            for (int i = 0; i < so_cac_bang; i++)
            {
                int ban_ghi_chuc_vu = 12 + i * 16;
                string the = Encoding.ASCII.GetString(du_lieu, ban_ghi_chuc_vu, 4);
                int do_lech = (int)DocUNguyen32(du_lieu, ban_ghi_chuc_vu + 8);
                anh_xa[the] = do_lech;
            }
            return anh_xa;
        }

        // TƯ DUY: Nhận dữ liệu phông và vị trí cmap, trả về ánh xạ ký tự sang ky_tu_glyph.
        private static Dictionary<char, ushort> PhanTichUnicodeBanDoKyTu(byte[] du_lieu, int ban_do_ky_tu_do_lech)
        {
            // Bước 1: Chọn bảng Unicode rồi đọc các đoạn ánh xạ.
            int bang = TimUnicodeBangCon(du_lieu, ban_do_ky_tu_do_lech);
            int doan_so_luong = DocUNguyen16(du_lieu, bang + 6) / 2;
            int ket_thuc_ma_chuc_vu = bang + 14;
            int bat_dau_ma_chuc_vu = ket_thuc_ma_chuc_vu + (doan_so_luong * 2) + 2;
            int ma_do_chenh_chuc_vu = bat_dau_ma_chuc_vu + (doan_so_luong * 2);
            int ma_khoang_do_lech_chuc_vu = ma_do_chenh_chuc_vu + (doan_so_luong * 2);

            var anh_xa = new Dictionary<char, ushort>();
            for (int doan = 0; doan < doan_so_luong; doan++)
            {
                ushort ket_thuc_ma = DocUNguyen16(du_lieu, ket_thuc_ma_chuc_vu + doan * 2);
                ushort bat_dau_ma = DocUNguyen16(du_lieu, bat_dau_ma_chuc_vu + doan * 2);
                short ma_do_chenh = DocNguyen16(du_lieu, ma_do_chenh_chuc_vu + doan * 2);
                ushort ma_khoang_do_lech = DocUNguyen16(du_lieu, ma_khoang_do_lech_chuc_vu + doan * 2);

                if (bat_dau_ma == 0xFFFF && ket_thuc_ma == 0xFFFF)
                    break;

                ThemDoanCacKyTuGlyph(du_lieu, anh_xa, bat_dau_ma, ket_thuc_ma, ma_do_chenh, ma_khoang_do_lech,
                    ma_khoang_do_lech_chuc_vu + doan * 2);
            }
            return anh_xa;
        }

        // TƯ DUY: Nhận bảng độ rộng phông và trả về độ rộng theo mã ky_tu_glyph.
        // TƯ DUY: Nhận các bảng phông, trả về đơn vị, chiều cao và số mục độ rộng.
        private static (int, int, int, int) DocPhongCacChiSo(byte[] du_lieu, Dictionary<string, int> cac_bang)
        {
            // Bước 1: Đọc đơn vị và tỷ lệ của phông trước khi quy đổi chiều cao.
            int dau = cac_bang["head"];
            int cac_don_vi_moi_em = DocUNguyen16(du_lieu, dau + 18);

            int hhea = cac_bang["hhea"];
            int do_vuon_len = TiLeChiTieu(DocNguyen16(du_lieu, hhea + 4), cac_don_vi_moi_em);
            int do_ha_xuong = TiLeChiTieu(DocNguyen16(du_lieu, hhea + 6), cac_don_vi_moi_em);
            int so_chi_so_ngang = DocUNguyen16(du_lieu, hhea + 34);
            return (cac_don_vi_moi_em, do_vuon_len, do_ha_xuong, so_chi_so_ngang);
        }

        // TƯ DUY: Nhận bảng độ rộng phông và trả về độ rộng theo mã ky_tu_glyph.
        private static ushort[] DocDoTienCacChieuRong(byte[] du_lieu, int hmtx, int so_cac_ky_tu_glyph, int so_chi_so_ngang)
        {
            // Bước 1: Dùng lại độ rộng cuối cho các ky_tu_glyph không có mục riêng.
            ushort[] do_tien_cac_chieu_rong = new ushort[so_cac_ky_tu_glyph];
            ushort cuoi_do_tien = 500;
            for (int g = 0; g < so_cac_ky_tu_glyph; g++)
            {
                if (g < so_chi_so_ngang)
                {
                    cuoi_do_tien = DocUNguyen16(du_lieu, hmtx + g * 4);
                    do_tien_cac_chieu_rong[g] = cuoi_do_tien;
                }
                else
                {
                    do_tien_cac_chieu_rong[g] = cuoi_do_tien;
                }
            }
            return do_tien_cac_chieu_rong;
        }

        // TƯ DUY: Nhận đường dẫn phông và trả về tên an toàn để ghi trong PDF.
        private static string TaoPhongTen(string phong_duong_dan)
        {
            // Bước 1: Giữ ký tự chữ và số trong tên tep, thay ký tự khác bằng gạch dưới.
            string goc_ten = Path.GetFileNameWithoutExtension(phong_duong_dan);
            var an_toan_ten = new StringBuilder("VietFont_");
            foreach (char ch in goc_ten)
                an_toan_ten.Append(char.IsLetterOrDigit(ch) ? ch : '_');
            return an_toan_ten.ToString();
        }

        // TƯ DUY: Nhận bộ ghi và các cặp ky_tu_glyph, ghi khối ánh xạ ký tự Unicode.
        private static void GhiUnicodeCacCap(StringBuilder sb, List<(ushort Gid, char Unicode)> cac_cap)
        {
            // Bước 1: Chia mỗi khối tối đa 100 mục theo định dạng bảng ánh xạ PDF.
            // PDF quy định mỗi khối beginbfchar tối đa 100 mục.
            for (int bat_dau = 0; bat_dau < cac_cap.Count; bat_dau += 100)
            {
                int lo_so_luong = Math.Min(100, cac_cap.Count - bat_dau);
                sb.AppendLine($"{lo_so_luong} beginbfchar");
                for (int i = 0; i < lo_so_luong; i++)
                {
                    (ushort ma_glyph, char ch) = cac_cap[bat_dau + i];
                    sb.AppendLine($"<{ma_glyph:X4}> <{(ushort)ch:X4}>");
                }
                sb.AppendLine("endbfchar");
            }
        }

        // TƯ DUY: Nhận dữ liệu phông và vị trí cmap, trả về vị trí bảng Unicode phù hợp.
        private static int TimUnicodeBangCon(byte[] du_lieu, int ban_do_ky_tu_do_lech)
        {
            // Bước 1: Ưu tiên bảng Windows, nếu thiếu thì dùng bảng Unicode dự phòng.
            int so_cac_bang_con = DocUNguyen16(du_lieu, ban_do_ky_tu_do_lech + 2);
            int da_chon_dinh_dang_4_do_lech = -1;
            int du_phong_dinh_dang_4_do_lech = -1;

            for (int i = 0; i < so_cac_bang_con; i++)
            {
                int chuc_vu = ban_do_ky_tu_do_lech + 4 + i * 8;
                ushort nen_tang_ma = DocUNguyen16(du_lieu, chuc_vu);
                ushort ma_hoa_ma = DocUNguyen16(du_lieu, chuc_vu + 2);
                int bang_con_do_lech = ban_do_ky_tu_do_lech + (int)DocUNguyen32(du_lieu, chuc_vu + 4);
                ushort dinh_dang = DocUNguyen16(du_lieu, bang_con_do_lech);

                if (dinh_dang == 4)
                {
                    if (nen_tang_ma == 3 && ma_hoa_ma == 1)
                        da_chon_dinh_dang_4_do_lech = bang_con_do_lech;
                    else if (nen_tang_ma == 0 && du_phong_dinh_dang_4_do_lech < 0)
                        du_phong_dinh_dang_4_do_lech = bang_con_do_lech;
                }
            }

            int bang = da_chon_dinh_dang_4_do_lech >= 0 ? da_chon_dinh_dang_4_do_lech : du_phong_dinh_dang_4_do_lech;
            if (bang < 0)
                throw new InvalidOperationException("Font TrueType không có bảng cmap Format 4 Unicode.");
            return bang;
        }

        // TƯ DUY: Nhận một đoạn cmap và điền các mã ky_tu_glyph tìm được vào ánh xạ ký tự.
        private static void ThemDoanCacKyTuGlyph(byte[] du_lieu, Dictionary<char, ushort> anh_xa,
            int bat_dau_ma, int ket_thuc_ma, short ma_do_chenh, ushort ma_khoang_do_lech, int khoang_o_trong)
        {
            // Bước 1: Dùng độ lệch trực tiếp hoặc đọc ky_tu_glyph từ bảng theo loại đoạn.
            for (int ma = bat_dau_ma; ma <= ket_thuc_ma; ma++)
            {
                ushort ky_tu_glyph_ma;
                if (ma_khoang_do_lech == 0)
                {
                    ky_tu_glyph_ma = unchecked((ushort)(ma + ma_do_chenh));
                }
                else
                {
                    int vi_tri_khoang = khoang_o_trong;
                    int ky_tu_glyph_dia_chi = vi_tri_khoang + ma_khoang_do_lech + (ma - bat_dau_ma) * 2;
                    ushort goc_ma_glyph = DocUNguyen16(du_lieu, ky_tu_glyph_dia_chi);
                    ky_tu_glyph_ma = goc_ma_glyph == 0 ? (ushort)0 : unchecked((ushort)(goc_ma_glyph + ma_do_chenh));
                }

                if (ky_tu_glyph_ma != 0)
                    anh_xa[(char)ma] = ky_tu_glyph_ma;
            }
        }

        // TƯ DUY: Nhận chỉ số phông và số đơn vị em, trả về giá trị được quy đổi.
        private static int TiLeChiTieu(int gia_tri, int cac_don_vi_moi_em)
        {
            // Bước 1: Quy về thang đo 1000 đơn vị dùng trong PDF.
            return (int)Math.Round(gia_tri * 1000.0 / cac_don_vi_moi_em);
        }

        // TƯ DUY: Nhận dữ liệu và do_lech, trả về số 16 bit không dấu.
        private static ushort DocUNguyen16(byte[] du_lieu, int chuc_vu)
        {
            // Bước 1: Đọc theo thứ tự byte của TrueType.
            return (ushort)((du_lieu[chuc_vu] << 8) | du_lieu[chuc_vu + 1]);
        }

        // TƯ DUY: Nhận dữ liệu và do_lech, trả về số 16 bit có dấu.
        private static short DocNguyen16(byte[] du_lieu, int chuc_vu)
        {
            // Bước 1: Diễn giải dấu theo cách biểu diễn của TrueType.
            return unchecked((short)((du_lieu[chuc_vu] << 8) | du_lieu[chuc_vu + 1]));
        }

        // TƯ DUY: Nhận dữ liệu và do_lech, trả về số 32 bit không dấu.
        private static uint DocUNguyen32(byte[] du_lieu, int chuc_vu)
        {
            // Bước 1: Ghép bốn byte theo thứ tự của TrueType.
            return ((uint)du_lieu[chuc_vu] << 24) | ((uint)du_lieu[chuc_vu + 1] << 16) | ((uint)du_lieu[chuc_vu + 2] << 8) | du_lieu[chuc_vu + 3];
        }
    }
}
