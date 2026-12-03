using System.Data;
using System.Text.RegularExpressions;
using BUS;
using DAO;
using Microsoft.Data.SqlClient;

namespace QuanLyNhanSu.KiemThu;

// Chỉ được gọi với database GUID do KiemThuTichHopSQL tạo và tự xóa.
internal static class KiemThuHopDong
{
    public static async Task ThucHienAsync(string chuoi_ket_noi, string goc)
    {
        var nhan_vien = BoTaoDichVu.TaoNhanVienDichVu(chuoi_ket_noi);
        NhanVien TaoNhanVien(string ten, decimal luong = 8000000) => new()
        {
            Ho = "Kiểm thử hợp đồng", TenRieng = ten, NgaySinh = new(1990, 1, 1),
            NgayVaoLam = new(2026, 2, 3), LuongCoBanHienHanh = luong, SoDienThoai = "0909876543"
        };
        var muc = TaoNhanVien("Thêm một");
        await nhan_vien.ThemAsync(muc);
        await XacNhanHopDongAsync(chuoi_ket_noi, muc.Ma, muc.NgayVaoLam, 8000000);
        muc.LuongCoBanHienHanh = 9000000;
        await nhan_vien.SuaAsync(muc);
        await XacNhanHopDongAsync(chuoi_ket_noi, muc.Ma, muc.NgayVaoLam, 8000000);

        NhanVien[] lo = [TaoNhanVien("Lô một"), TaoNhanVien("Lô hai", 8100000)];
        await nhan_vien.ThemLoAsync(lo);
        foreach (var nguoi in lo)
            await XacNhanHopDongAsync(chuoi_ket_noi, nguoi.Ma, nguoi.NgayVaoLam, nguoi.LuongCoBanHienHanh);

        long so_nhan_vien = await DemAsync(chuoi_ket_noi, "SELECT COUNT_BIG(*) FROM dbo.Employees;");
        long so_hop_dong = await DemAsync(chuoi_ket_noi, "SELECT COUNT_BIG(*) FROM dbo.Contracts;");
        await ThucThiAsync(chuoi_ket_noi,
            "ALTER TABLE dbo.Contracts ADD CONSTRAINT CK_KiemThu_LoiTaoHopDong CHECK (BaseSalary<>9876543.21);");
        try
        {
            var loi_mot = TaoNhanVien("Lỗi hợp đồng", 9876543.21m);
            await ChuongTrinh.KiemTraBaoLoi<InvalidOperationException>(() => nhan_vien.ThemAsync(loi_mot));
            NhanVien[] lo_loi = [TaoNhanVien("Đầu lô hợp lệ"), TaoNhanVien("Cuối lô lỗi", 9876543.21m)];
            await ChuongTrinh.KiemTraBaoLoi<InvalidOperationException>(() => nhan_vien.ThemLoAsync(lo_loi));
            ChuongTrinh.XacNhan(loi_mot.Ma == "" && lo_loi.All(nguoi => nguoi.Ma == "")
                && await DemAsync(chuoi_ket_noi, "SELECT COUNT_BIG(*) FROM dbo.Employees;") == so_nhan_vien
                && await DemAsync(chuoi_ket_noi, "SELECT COUNT_BIG(*) FROM dbo.Contracts;") == so_hop_dong,
                "Tạo hợp đồng lỗi rollback cả nhân viên/hợp đồng trong thao tác đơn và toàn bộ lô.");
        }
        finally
        {
            await ThucThiAsync(chuoi_ket_noi, "ALTER TABLE dbo.Contracts DROP CONSTRAINT CK_KiemThu_LoiTaoHopDong;");
        }

        await ChuongTrinh.KiemTraBaoLoi<InvalidOperationException>(() => nhan_vien.XoaAsync(muc.Ma));
        await XoaHopDongAsync(chuoi_ket_noi, muc.Ma);
        long so_thieu = await DemAsync(chuoi_ket_noi,
            "SELECT COUNT_BIG(*) FROM dbo.Employees e WHERE NOT EXISTS(SELECT 1 FROM dbo.Contracts c WHERE c.Employee_ID=e.Employee_ID);");
        long truoc_bo_sung = await DemAsync(chuoi_ket_noi, "SELECT COUNT_BIG(*) FROM dbo.Contracts;");
        string kich_ban = await File.ReadAllTextAsync(Path.Combine(goc, "co_so_du_lieu/13_BoSungHopDongNhanVien.sql"));
        string ten_database = new SqlConnectionStringBuilder(chuoi_ket_noi).InitialCatalog;
        kich_ban = kich_ban.Replace("HumanResourceManagement", ten_database);
        for (int lan = 0; lan < 2; lan++)
        {
            foreach (string lenh in Regex.Split(kich_ban, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
                if (!string.IsNullOrWhiteSpace(lenh)) await ThucThiAsync(chuoi_ket_noi, lenh);
            ChuongTrinh.XacNhan(await DemAsync(chuoi_ket_noi, "SELECT COUNT_BIG(*) FROM dbo.Contracts;") == truoc_bo_sung + so_thieu,
                "Script bổ sung đủ hợp đồng còn thiếu, chạy lại không sinh trùng.");
        }
        await XacNhanHopDongAsync(chuoi_ket_noi, muc.Ma, muc.NgayVaoLam, 9000000);
        foreach (var nguoi in lo.Append(muc))
        {
            await XoaHopDongAsync(chuoi_ket_noi, nguoi.Ma);
            await nhan_vien.XoaAsync(nguoi.Ma);
        }
        Console.WriteLine("PASS SQL: tự tạo hợp đồng, nhập lô, không tạo lại khi sửa, rollback khi lỗi và bổ sung không trùng.");
    }

    public static async Task XacNhanHopDongAsync(string chuoi_ket_noi, string ma, DateTime ngay, decimal luong)
    {
        using var ket_noi = new SqlConnection(chuoi_ket_noi);
        await ket_noi.OpenAsync();
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = "SELECT Contract_ID,StartDate,EndDate,BaseSalary,ContractType,Status FROM dbo.Contracts WHERE Employee_ID=@Ma;";
        lenh.Parameters.Add("@Ma", SqlDbType.VarChar, 25).Value = ma;
        using var doc = await lenh.ExecuteReaderAsync();
        ChuongTrinh.XacNhan(await doc.ReadAsync() && doc.GetString(0).StartsWith("HD") && doc.GetDateTime(1) == ngay.Date
            && doc.IsDBNull(2) && doc.GetDecimal(3) == luong && doc.GetString(4) == "Không xác định thời hạn"
            && doc.GetString(5) == "Còn hiệu lực" && !await doc.ReadAsync(),
            "Nhân viên có đúng một hợp đồng, đúng mã liên kết, ngày vào làm, lương và loại hợp đồng.");
    }

    // Dọn dữ liệu do kiểm thử tạo; không gọi trên database người dùng.
    public static async Task XoaHopDongAsync(string chuoi_ket_noi, params string[] cac_ma)
    {
        using var ket_noi = new SqlConnection(chuoi_ket_noi);
        await ket_noi.OpenAsync();
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = "DELETE dbo.Contracts WHERE Employee_ID=@Ma;";
        var tham_so = lenh.Parameters.Add("@Ma", SqlDbType.VarChar, 25);
        foreach (string ma in cac_ma)
        {
            tham_so.Value = ma;
            await lenh.ExecuteNonQueryAsync();
        }
    }

    private static async Task<long> DemAsync(string chuoi_ket_noi, string sql)
    {
        using var ket_noi = new SqlConnection(chuoi_ket_noi);
        await ket_noi.OpenAsync();
        using var lenh = new SqlCommand(sql, ket_noi);
        return Convert.ToInt64(await lenh.ExecuteScalarAsync());
    }

    private static async Task ThucThiAsync(string chuoi_ket_noi, string sql)
    {
        using var ket_noi = new SqlConnection(chuoi_ket_noi);
        await ket_noi.OpenAsync();
        using var lenh = new SqlCommand(sql, ket_noi);
        await lenh.ExecuteNonQueryAsync();
    }
}
