using DAO;

namespace BUS;

// Xuất đúng dữ liệu đang hiển thị, dùng bộ ghi XLS hiện có của dự án.
public sealed class XuatThongKeDuAnExcelBUS
{
    public void XuatXLS(string tep_duong_dan, BangThongKe bang_thong_ke)
    {
        ArgumentNullException.ThrowIfNull(bang_thong_ke);
        if (string.IsNullOrWhiteSpace(tep_duong_dan)) throw new ArgumentException("Chọn đường dẫn xuất Excel.");
        if (bang_thong_ke.CacDong.Count > 65530) throw new ArgumentException("Quá giới hạn dòng XLS. Hãy rút ngắn khoảng ngày.");
        var cac_dong = new List<IReadOnlyList<object?>>
        {
            new object?[] { bang_thong_ke.TieuDe },
            new object?[] { "Từ ngày", bang_thong_ke.TuNgay, "Đến ngày", bang_thong_ke.DenNgay },
            new object?[] { bang_thong_ke.NgayCoSo },
            new object?[] { "Đơn vị", bang_thong_ke.DonVi },
            new object?[] { bang_thong_ke.NhomTieuDe, bang_thong_ke.CacCot[0], bang_thong_ke.CacCot[1], bang_thong_ke.CacCot[2] }
        };
        foreach (var dong in bang_thong_ke.CacDong)
            cac_dong.Add(new object?[] { dong.Nhan, dong.Dau, dong.ThuHai, dong.ThuBa });
        cac_dong.Add(new object?[] { "TỔNG CỘNG", bang_thong_ke.KhoangCacTong[0], bang_thong_ke.KhoangCacTong[1], bang_thong_ke.KhoangCacTong[2] });
        BoMaHoaSoTinhXLS.GhiXLS(tep_duong_dan, "ThongKe", cac_dong);
    }

    public void XuatXLS(string tep_duong_dan, BangThongKeDuAn bang_thong_ke)
    {
        ArgumentNullException.ThrowIfNull(bang_thong_ke);
        if (string.IsNullOrWhiteSpace(tep_duong_dan))
            throw new ArgumentException("Chọn đường dẫn xuất Excel.");
        if (bang_thong_ke.CacDong.Count > 65532)
            throw new ArgumentException("Tệp XLS hỗ trợ tối đa 65.536 dòng. Hãy rút ngắn khoảng ngày hoặc chọn thống kê theo tháng/quý.");

        var cac_dong = new List<IReadOnlyList<object?>>
        {
            new object?[] { "BÁO CÁO THỐNG KÊ DỰ ÁN" },
            new object?[] { "Từ ngày", bang_thong_ke.TuNgay, "Đến ngày", bang_thong_ke.DenNgay },
            new object?[] { "Kỳ", "Ngân sách (VNĐ)", "Phụ cấp (VNĐ)", "Thưởng (VNĐ)" }
        };
        foreach (var dong in bang_thong_ke.CacDong)
            cac_dong.Add(new object?[] { dong.KyTen, dong.NganSach, dong.PhuCap, dong.Thuong });
        cac_dong.Add(new object?[] { "TỔNG CỘNG", bang_thong_ke.KhoangTongHop.TongNganSach,
            bang_thong_ke.KhoangTongHop.TongPhuCap, bang_thong_ke.KhoangTongHop.TongThuong });
        BoMaHoaSoTinhXLS.GhiXLS(tep_duong_dan, "ThongKeDuAn", cac_dong);
    }
}
