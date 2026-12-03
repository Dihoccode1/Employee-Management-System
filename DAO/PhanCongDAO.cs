using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class PhanCongDAO : IPhanCongDAO
{
    private readonly MyConnection _bo_tao_ket_noi;

    public PhanCongDAO(MyConnection bo_tao_ket_noi)
    {
        _bo_tao_ket_noi = bo_tao_ket_noi;
    }

    // Xem trước mã không làm tăng sequence; INSERT vẫn sinh mã chính thức.
    public async Task<string> XemMaTiepTheoAsync()
    {
        using var ket_noi = _bo_tao_ket_noi.TaoKetNoi();
        await ket_noi.OpenAsync();
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            SELECT 'PC' + FORMAT(
                CASE WHEN last_used_value IS NULL THEN CONVERT(bigint, start_value)
                     ELSE CONVERT(bigint, current_value) + CONVERT(bigint, increment) END, '000')
            FROM sys.sequences WHERE object_id = OBJECT_ID(N'dbo.Assignments_KeySequence');
            """;
        return await lenh.ExecuteScalarAsync() as string
            ?? throw new InvalidOperationException("Không tìm thấy bộ sinh mã phân công trong database.");
    }

    public async Task<List<PhanCong>> LayDanhSachAsync()
    {
        var cac_muc = new List<PhanCong>();
        using var ket_noi = _bo_tao_ket_noi.TaoKetNoi();
        await ket_noi.OpenAsync();
        await DamBaoDongGopDiemCotAsync(ket_noi);
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            SELECT a.Assignment_ID,
                   a.Task_ID,
                   a.Employee_ID,
                   a.AssignedDate,
                   a.StartDate,
                   a.Deadline,
                   a.CompletedDate,
                   a.CompletionPercentage,
                   a.ContributionScore,
                   a.Status,
                   a.Notes,
                   t.Name AS TaskName,
                   e.FullName AS EmployeeName,
                   p.Name AS ProjectName
            FROM dbo.Assignments a
            JOIN dbo.ProjectTasks t ON t.Task_ID = a.Task_ID
            JOIN dbo.ProjectDetails d ON d.ProjectDetail_ID = t.ProjectDetail_ID
            JOIN dbo.Projects p ON p.Project_ID = d.Project_ID
            JOIN dbo.Employees e ON e.Employee_ID = a.Employee_ID
            ORDER BY a.Assignment_ID DESC;
            """;
        using var bo_doc = await lenh.ExecuteReaderAsync();
        while (await bo_doc.ReadAsync())
        {
            cac_muc.Add(new PhanCong
            {
                Ma = bo_doc.GetString(bo_doc.GetOrdinal("Assignment_ID")),
                CongViecMa = bo_doc.GetString(bo_doc.GetOrdinal("Task_ID")),
                MaNhanVien = bo_doc.GetString(bo_doc.GetOrdinal("Employee_ID")),
                NgayPhanCong = bo_doc.GetDateTime(bo_doc.GetOrdinal("AssignedDate")),
                NgayBatDau = bo_doc.GetDateTime(bo_doc.GetOrdinal("StartDate")),
                HanHoanThanh = bo_doc.GetDateTime(bo_doc.GetOrdinal("Deadline")),
                NgayHoanThanh = bo_doc.IsDBNull(bo_doc.GetOrdinal("CompletedDate")) ? null : bo_doc.GetDateTime(bo_doc.GetOrdinal("CompletedDate")),
                PhanTramHoanThanh = bo_doc.GetDecimal(bo_doc.GetOrdinal("CompletionPercentage")),
                DiemDongGop = bo_doc.GetDecimal(bo_doc.GetOrdinal("ContributionScore")),
                TrangThai = bo_doc.GetString(bo_doc.GetOrdinal("Status")),
                GhiChu = bo_doc.GetString(bo_doc.GetOrdinal("Notes")),
                TenCongViec = bo_doc.GetString(bo_doc.GetOrdinal("TaskName")),
                TenNhanVien = bo_doc.GetString(bo_doc.GetOrdinal("EmployeeName")),
                TenDuAn = bo_doc.GetString(bo_doc.GetOrdinal("ProjectName")),
            });
        }
        return cac_muc;
    }

    public async Task<string> ThemAsync(PhanCong muc)
    {
        using var ket_noi = _bo_tao_ket_noi.TaoKetNoi();
        await ket_noi.OpenAsync();
        await DamBaoDongGopDiemCotAsync(ket_noi);
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            INSERT INTO dbo.Assignments
                (Task_ID,
                 Employee_ID,
                 AssignedDate,
                 StartDate,
                 Deadline,
                 CompletedDate,
                 CompletionPercentage,
                 ContributionScore,
                 Status,
                 Notes)
            OUTPUT INSERTED.Assignment_ID
            VALUES
                (@TaskId,
                 @EmployeeId,
                 @AssignedDate,
                 @StartDate,
                 @Deadline,
                 @CompletedDate,
                 @CompletionPercentage,
                 @ContributionScore,
                 @Status,
                 @Notes);
            """;
        GanThamSo(lenh, muc);
        try
        {
            return Convert.ToString(await lenh.ExecuteScalarAsync())!;
        }
        catch (SqlException ngoai_le)
        {
            throw HoTroThamSoSQL.TaoLoiGhiDuLieu(ngoai_le);
        }
    }

    public async Task SuaAsync(PhanCong muc)
    {
        using var ket_noi = _bo_tao_ket_noi.TaoKetNoi();
        await ket_noi.OpenAsync();
        await DamBaoDongGopDiemCotAsync(ket_noi);
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            UPDATE dbo.Assignments
            SET Task_ID = @TaskId,
                Employee_ID = @EmployeeId,
                AssignedDate = @AssignedDate,
                StartDate = @StartDate,
                Deadline = @Deadline,
                CompletedDate = @CompletedDate,
                CompletionPercentage = @CompletionPercentage,
                ContributionScore = @ContributionScore,
                Status = @Status,
                Notes = @Notes
            WHERE Assignment_ID = @Id;
            """;
        lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = muc.Ma;
        GanThamSo(lenh, muc);
        try
        {
            if (await lenh.ExecuteNonQueryAsync() == 0)
                throw new InvalidOperationException("Bản ghi không còn tồn tại. Vui lòng tải lại.");
        }
        catch (SqlException ngoai_le)
        {
            throw HoTroThamSoSQL.TaoLoiGhiDuLieu(ngoai_le);
        }
    }

    public async Task XoaAsync(string id)
    {
        using var ket_noi = _bo_tao_ket_noi.TaoKetNoi();
        await ket_noi.OpenAsync();
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = "DELETE FROM dbo.Assignments WHERE Assignment_ID = @Id;";
        lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = id;
        try
        {
            // Khóa ngoại trong SQL Server chặn xóa khi còn dữ liệu con.
            if (await lenh.ExecuteNonQueryAsync() == 0)
                throw new InvalidOperationException("Bản ghi không còn tồn tại. Vui lòng tải lại.");
        }
        catch (SqlException ngoai_le) when (ngoai_le.Number == 547)
        {
            throw new InvalidOperationException("Không thể xóa vì còn dữ liệu liên quan. Hãy xóa dữ liệu con trước.", ngoai_le);
        }
    }

    private static void GanThamSo(SqlCommand lenh, PhanCong muc)
    {
        // Dùng tham số để dữ liệu nhập không trở thành một phần của câu SQL.
        lenh.Parameters.Add("@TaskId", SqlDbType.VarChar, 25).Value = muc.CongViecMa;
        lenh.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = muc.MaNhanVien;
        lenh.Parameters.Add("@AssignedDate", SqlDbType.Date).Value = muc.NgayPhanCong.Date;
        lenh.Parameters.Add("@StartDate", SqlDbType.Date).Value = muc.NgayBatDau.Date;
        lenh.Parameters.Add("@Deadline", SqlDbType.Date).Value = muc.HanHoanThanh.Date;
        lenh.Parameters.Add("@CompletedDate", SqlDbType.Date).Value = (object?)muc.NgayHoanThanh?.Date ?? DBNull.Value;
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@CompletionPercentage", muc.PhanTramHoanThanh, 5);
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@ContributionScore", muc.DiemDongGop, 5);
        lenh.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = muc.TrangThai;
        lenh.Parameters.Add("@Notes", SqlDbType.NVarChar, 2000).Value = muc.GhiChu;
    }

    private static async Task DamBaoDongGopDiemCotAsync(SqlConnection ket_noi)
    {
        // Tự động bổ sung cột DiemDongGop nếu CSDL cũ chưa chạy migration mới.
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            IF OBJECT_ID(N'dbo.Assignments', N'U') IS NOT NULL
               AND COL_LENGTH(N'dbo.Assignments', N'ContributionScore') IS NULL
                ALTER TABLE dbo.Assignments ADD ContributionScore DECIMAL(5,2) NOT NULL
                    CONSTRAINT DF_Assignments_ContributionScore DEFAULT (0)
                    CONSTRAINT CK_Assignments_ContributionScore CHECK (ContributionScore BETWEEN 0 AND 100);
            """;
        await lenh.ExecuteNonQueryAsync();
    }
}
