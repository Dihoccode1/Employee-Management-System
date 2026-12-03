using BUS;
using DAO;

namespace QuanLyNhanSu.KiemThu;

internal static class KiemThuGiaiThichLuong
{
    public static async Task ThucHienAsync()
    {
        var dich_vu = BoTaoDichVu.TaoBangLuongDichVu("");
        var nguon = new NguonChiTietBangLuong
        {
            HoSo = new() { MaNhanVien = "NV001", TenNhanVien = "Nguyễn Hải", NgayVaoLam = new(2015, 1, 1),
                MaChucVu = "CV001", TenChucVu = "Trưởng nhóm", PhuCapChucVuQuyDinh = 500, LuongCoBan = 6000000 },
            CongThang = new() { Ma = "CCT001", MaNhanVien = "NV001", Thang = 9, Nam = 2026,
                NgayCongChuan = 26, NgayDiLam = 20, NgayNghiHuongLuong = 2, NgayCongTinhLuong = 22, NgayNghiKhongPhep = 1 },
            KhenThuong =
            [
                new() { Ma = "KT001", MaQuyDinhThuong = "QDT001", QuyDinhTen = "Quốc khánh", LyDo = "Thưởng Quốc khánh 2/9", SoTienThuong = 500, NgayThuong = new(2026,9,2) },
                new() { Ma = "KT002", QuyDinhTen = "Chuyên cần", LyDo = "Chuyên cần tháng 9", SoTienThuong = 250 },
                new() { Ma = "KT003", MaDuAn = "DA001", TenDuAn = "Dự án A", LyDo = "Hoàn thành giai đoạn 1", SoTienThuong = 200 },
                new() { Ma = "KT004", MaDuAn = "DA002", TenDuAn = "Dự án B", LyDo = "Bàn giao", SoTienThuong = 800 }
            ],
            PhuCap =
            [
                new() { Ma = "PCNV001", LyDo = "Thâm niên", SoTienPhuCap = 100 },
                new() { Ma = "PCNV002", LyDo = "Bổ sung thâm niên", SoTienPhuCap = 300 },
                new() { Ma = "PCNV003", MaDuAn = "DA001", TenDuAn = "Dự án A", LyDo = "Đi công tác", SoTienPhuCap = 200 },
                new() { Ma = "PCNV004", MaDuAn = "DA002", TenDuAn = "Dự án B", LyDo = "Trực dự án", SoTienPhuCap = 400 }
            ]
        };
        var bl = new BangLuong
        {
            Ma = "BL001", MaNhanVien = "NV001", MaChamCongThang = "CCT001", ThangLuong = 9, NamLuong = 2026,
            LuongCoBan = 6000000, NgayCong = 22, ThuongLeTet = 750, ThuongDuAn = 1000,
            PhuCapThamNien = 400, PhuCapDuAn = 600, PhuCapChucVu = 600, TienPhat = 100,
            LyDoPhat = "Đi muộn theo biên bản BB001", LyDoPhuCapChucVu = "Kiêm nhiệm nhóm dự án",
            LuongThucNhan = 5080173.08m, NguonChiTiet = nguon
        };
        foreach (string cot in new[] { nameof(BangLuong.ThuongLeTet), nameof(BangLuong.ThuongDuAn),
            nameof(BangLuong.PhuCapThamNien), nameof(BangLuong.PhuCapDuAn) })
        {
            var chi_tiet = await dich_vu.LayGiaiThichAsync(bl, cot);
            ChuongTrinh.XacNhan(chi_tiet.NguonDaLuu && chi_tiet.CacDong.Count == 2 && chi_tiet.TongNguon == chi_tiet.SoDaLuu,
                "Mỗi loại khoản cộng đúng các chứng từ riêng và đối chiếu tổng chính xác.");
        }
        var thuong = await dich_vu.LayGiaiThichAsync(bl, nameof(BangLuong.ThuongLeTet));
        ChuongTrinh.XacNhan(thuong.CacDong[0].Contains("KT001") && thuong.CacDong[0].Contains("Thưởng Quốc khánh 2/9")
            && thuong.CacDong[1].Contains("Chuyên cần tháng 9"), "Hiện đúng thưởng lễ nào và khoản thưởng chuyên cần thực tế.");
        var du_an = await dich_vu.LayGiaiThichAsync(bl, nameof(BangLuong.ThuongDuAn));
        ChuongTrinh.XacNhan(du_an.CacDong[0].Contains("DA001") && du_an.CacDong[0].Contains("Dự án A")
            && du_an.CacDong[1].Contains("DA002"), "Thưởng dự án có mã, tên và từng số tiền tương ứng.");
        var phat = await dich_vu.LayGiaiThichAsync(bl, nameof(BangLuong.TienPhat));
        ChuongTrinh.XacNhan(phat.CacDong[0].Contains(bl.LyDoPhat), "Tiền phạt hiện đúng lý do được nhập, không suy đoán từ ngày nghỉ.");
        var phat_co_quy_dinh = await dich_vu.LayGiaiThichAsync(bl with { MaQuyDinhPhat = "QDP001",
            QuyDinhPhat = new() { Ma = "QDP001", Ten = "Đi trễ dưới 30 phút", SoTienPhat = 100, NgayHieuLuc = new(2026,1,1) } }, nameof(BangLuong.TienPhat));
        ChuongTrinh.XacNhan(phat_co_quy_dinh.CacDong.Any(d => d.Contains("QDP001"))
            && phat_co_quy_dinh.CacDong[0].Contains(bl.LyDoPhat), "Chi tiết phạt có mã quy định và lý do áp dụng riêng.");
        var phat_cu = await dich_vu.LayGiaiThichAsync(bl with { LyDoPhat = "" }, nameof(BangLuong.TienPhat));
        ChuongTrinh.XacNhan(phat_cu.CacDong[0].Any(o => o is string chu && chu.Contains("Chưa có lý do phạt")),
            "Tiền phạt thiếu lý do được báo rõ thay vì bịa nguyên nhân.");
        var chuc_vu = await dich_vu.LayGiaiThichAsync(bl, nameof(BangLuong.PhuCapChucVu));
        ChuongTrinh.XacNhan(chuc_vu.CacDong[0].Contains("CV001") && chuc_vu.CacDong[0].Contains(bl.LyDoPhuCapChucVu),
            "Phụ cấp chức vụ hiện mã chức vụ và ghi chú điều chỉnh.");
        var cong = await dich_vu.LayGiaiThichAsync(bl, nameof(BangLuong.NgayCong));
        ChuongTrinh.XacNhan(cong.TongNguon == 22 && cong.DonVi == "ngày", "Giải thích công theo bản chấm công đã lưu.");
        var luong = await dich_vu.LayGiaiThichAsync(bl, nameof(BangLuong.LuongCoBan));
        ChuongTrinh.XacNhan(luong.TongNguon == 6000000, "Lương cơ bản đối chiếu đúng nguồn hồ sơ.");
        var thuc_nhan = await dich_vu.LayGiaiThichAsync(bl, nameof(BangLuong.LuongThucNhan));
        ChuongTrinh.XacNhan(thuc_nhan.TongNguon == bl.LuongThucNhan, "Công thức thực nhận khớp đến hai chữ số lẻ.");
        var rong = await dich_vu.LayGiaiThichAsync(bl with { ThuongLeTet = 0, NguonChiTiet = new() }, nameof(BangLuong.ThuongLeTet));
        ChuongTrinh.XacNhan(rong.CacDong.Count == 0 && rong.TongNguon == 0, "Khoản bằng không không tự sinh chứng từ.");
        var tat_ca = await dich_vu.LayTatCaGiaiThichAsync(bl);
        ChuongTrinh.XacNhan(tat_ca.Count == 9 && tat_ca.All(k => k.NguonDaLuu)
            && tat_ca.Select(k => k.ThuocTinh).Distinct().Count() == 9
            && tat_ca.Single(k => k.ThuocTinh == nameof(BangLuong.ThuongDuAn)).TieuDe == du_an.TieuDe
            && tat_ca.Single(k => k.TieuDe == du_an.TieuDe).CacDong[1].Contains("DA002")
            && tat_ca.Single(k => k.TieuDe == phat.TieuDe).CacDong[0].Contains(bl.LyDoPhat),
            "Xem chi tiết có đủ chín phần, giữ đúng dự án, lý do và trạng thái nguồn đã lưu.");
    }
}
