using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class ChamCongDAO(MyConnection ket_noi_bo_tao)
{
    public Task<string> XemMaTiepTheoAsync() => new TruyVanLuong(ket_noi_bo_tao).XemMaTiepTheoAsync("dbo.Attendance_KeySequence", "CC");

    public async Task<List<ChamCong>> LayDanhSachAsync()
    {
        using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync();
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            SELECT a.Attendance_ID, a.Employee_ID, a.AttendanceStatus_ID, a.WorkDate,
                   a.CheckIn, a.CheckOut, a.AttendanceStatus, e.FullName
            FROM dbo.Attendance AS a
            JOIN dbo.Employees AS e ON e.Employee_ID = a.Employee_ID
            ORDER BY a.WorkDate DESC, a.Attendance_ID DESC;
            """;

        var cac_ban_ghi = new List<ChamCong>();
        using var bo_doc = await lenh.ExecuteReaderAsync();
        while (await bo_doc.ReadAsync())
        {
            cac_ban_ghi.Add(new ChamCong
            {
                Ma = bo_doc.GetString(0),
                MaNhanVien = bo_doc.GetString(1),
                MaTrangThaiChamCong = bo_doc.GetString(2),
                NgayLamViec = bo_doc.GetDateTime(3),
                GioVao = bo_doc.GetTimeSpan(4),
                GioRa = bo_doc.GetTimeSpan(5),
                ChamCongTrangThai = bo_doc.GetString(6),
                TenNhanVien = bo_doc.GetString(7)
            });
        }

        return cac_ban_ghi;
    }

    public async Task<string> LuuAsync(ChamCong ban_ghi)
    {
        using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync();
        using var lenh = ket_noi.CreateCommand();

        // Lấy tên trạng thái từ bảng cha ngay khi lưu để mã và tên khớp nhau.
        lenh.CommandText = string.IsNullOrEmpty(ban_ghi.Ma)
            ? """
                INSERT dbo.Attendance
                    (Employee_ID, AttendanceStatus_ID, WorkDate, CheckIn, CheckOut, AttendanceStatus)
                OUTPUT INSERTED.Attendance_ID
                SELECT @EmployeeId, s.AttendanceStatus_ID, @WorkDate, @CheckIn, @CheckOut, s.AttendanceStatus
                FROM dbo.AttendanceStatuses AS s
                WHERE s.AttendanceStatus_ID = @StatusId;
                """
            : """
                UPDATE a
                SET Employee_ID = @EmployeeId, AttendanceStatus_ID = s.AttendanceStatus_ID, WorkDate = @WorkDate,
                    CheckIn = @CheckIn, CheckOut = @CheckOut, AttendanceStatus = s.AttendanceStatus
                OUTPUT INSERTED.Attendance_ID
                FROM dbo.Attendance AS a
                JOIN dbo.AttendanceStatuses AS s ON s.AttendanceStatus_ID = @StatusId
                WHERE a.Attendance_ID = @Id;
                """;

        lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = ban_ghi.Ma;
        lenh.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = ban_ghi.MaNhanVien;
        lenh.Parameters.Add("@StatusId", SqlDbType.VarChar, 25).Value = ban_ghi.MaTrangThaiChamCong;
        lenh.Parameters.Add("@WorkDate", SqlDbType.Date).Value = ban_ghi.NgayLamViec.Date;
        lenh.Parameters.Add("@CheckIn", SqlDbType.Time).Value = ban_ghi.GioVao;
        lenh.Parameters.Add("@CheckOut", SqlDbType.Time).Value = ban_ghi.GioRa;
        return await LuuAsync(lenh);
    }

    public Task XoaAsync(string ban_ghi_ma) =>
        XoaAsync("DELETE FROM dbo.Attendance WHERE Attendance_ID = @Id;", ban_ghi_ma);

    private static async Task<string> LuuAsync(SqlCommand lenh)
    {
        try
        {
            if (await lenh.ExecuteScalarAsync() is string da_luu_ma)
                return da_luu_ma;

            throw new InvalidOperationException("Bản ghi hoặc trạng thái đã thay đổi. Hãy tải lại danh sách.");
        }
        catch (SqlException ngoai_le)
        {
            throw HoTroThamSoSQL.TaoLoiGhiDuLieu(ngoai_le);
        }
    }

    private async Task XoaAsync(string sql, string id)
    {
        using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync();
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = sql;
        lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = id;

        try
        {
            if (await lenh.ExecuteNonQueryAsync() == 0)
                throw new InvalidOperationException("Bản ghi đã bị xóa. Hãy tải lại danh sách.");
        }
        catch (SqlException ngoai_le) when (ngoai_le.Number == 547)
        {
            // SQL Server bảo vệ các bản ghi đang được bảng khác tham chiếu.
            throw new InvalidOperationException("Không thể xóa vì vẫn còn dữ liệu liên quan.", ngoai_le);
        }
    }
}
