using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class CongViecDuAnDAO : ICongViecDuAnDAO
{
    private readonly MyConnection _bo_tao_ket_noi;

    public CongViecDuAnDAO(MyConnection bo_tao_ket_noi)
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
            SELECT 'CVIEC' + FORMAT(
                CASE WHEN last_used_value IS NULL THEN CONVERT(bigint, start_value)
                     ELSE CONVERT(bigint, current_value) + CONVERT(bigint, increment) END, '000')
            FROM sys.sequences WHERE object_id = OBJECT_ID(N'dbo.ProjectTasks_KeySequence');
            """;
        return await lenh.ExecuteScalarAsync() as string
            ?? throw new InvalidOperationException("Không tìm thấy bộ sinh mã công việc trong database.");
    }

    public async Task<List<CongViecDuAn>> LayDanhSachAsync()
    {
        var cac_muc = new List<CongViecDuAn>();
        using var ket_noi = _bo_tao_ket_noi.TaoKetNoi();
        await ket_noi.OpenAsync();
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            SELECT t.Task_ID,
                   t.ProjectDetail_ID,
                   t.Name,
                   t.Description,
                   t.Type,
                   t.Priority,
                   t.StartDate,
                   t.Deadline,
                   t.CompletedDate,
                   t.EstimatedHours,
                   t.CompletionPercentage,
                   t.Status,
                   t.Notes,
                   p.Name AS ProjectName
            FROM dbo.ProjectTasks t
            JOIN dbo.ProjectDetails d ON d.ProjectDetail_ID = t.ProjectDetail_ID
            JOIN dbo.Projects p ON p.Project_ID = d.Project_ID
            ORDER BY t.Task_ID DESC;
            """;
        using var bo_doc = await lenh.ExecuteReaderAsync();
        while (await bo_doc.ReadAsync())
        {
            cac_muc.Add(new CongViecDuAn
            {
                Ma = bo_doc.GetString(bo_doc.GetOrdinal("Task_ID")),
                MaChiTietDuAn = bo_doc.GetString(bo_doc.GetOrdinal("ProjectDetail_ID")),
                Ten = bo_doc.GetString(bo_doc.GetOrdinal("Name")),
                MoTa = bo_doc.GetString(bo_doc.GetOrdinal("Description")),
                Loai = bo_doc.GetString(bo_doc.GetOrdinal("Type")),
                DoUuTien = bo_doc.GetString(bo_doc.GetOrdinal("Priority")),
                NgayBatDau = bo_doc.GetDateTime(bo_doc.GetOrdinal("StartDate")),
                HanHoanThanh = bo_doc.GetDateTime(bo_doc.GetOrdinal("Deadline")),
                NgayHoanThanh = bo_doc.IsDBNull(bo_doc.GetOrdinal("CompletedDate")) ? null : bo_doc.GetDateTime(bo_doc.GetOrdinal("CompletedDate")),
                GioDuKien = bo_doc.GetDecimal(bo_doc.GetOrdinal("EstimatedHours")),
                PhanTramHoanThanh = bo_doc.GetDecimal(bo_doc.GetOrdinal("CompletionPercentage")),
                TrangThai = bo_doc.GetString(bo_doc.GetOrdinal("Status")),
                GhiChu = bo_doc.GetString(bo_doc.GetOrdinal("Notes")),
                TenDuAn = bo_doc.GetString(bo_doc.GetOrdinal("ProjectName")),
            });
        }
        return cac_muc;
    }

    public async Task<string> ThemAsync(CongViecDuAn muc)
    {
        using var ket_noi = _bo_tao_ket_noi.TaoKetNoi();
        await ket_noi.OpenAsync();
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            INSERT INTO dbo.ProjectTasks
                (ProjectDetail_ID,
                 Name,
                 Description,
                 Type,
                 Priority,
                 StartDate,
                 Deadline,
                 CompletedDate,
                 EstimatedHours,
                 CompletionPercentage,
                 Status,
                 Notes)
            OUTPUT INSERTED.Task_ID
            VALUES
                (@ProjectDetailId,
                 @Name,
                 @Description,
                 @Type,
                 @Priority,
                 @StartDate,
                 @Deadline,
                 @CompletedDate,
                 @EstimatedHours,
                 @CompletionPercentage,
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

    public async Task SuaAsync(CongViecDuAn muc)
    {
        using var ket_noi = _bo_tao_ket_noi.TaoKetNoi();
        await ket_noi.OpenAsync();
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            UPDATE dbo.ProjectTasks
            SET ProjectDetail_ID = @ProjectDetailId,
                Name = @Name,
                Description = @Description,
                Type = @Type,
                Priority = @Priority,
                StartDate = @StartDate,
                Deadline = @Deadline,
                CompletedDate = @CompletedDate,
                EstimatedHours = @EstimatedHours,
                CompletionPercentage = @CompletionPercentage,
                Status = @Status,
                Notes = @Notes
            WHERE Task_ID = @Id;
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
        lenh.CommandText = "DELETE FROM dbo.ProjectTasks WHERE Task_ID = @Id;";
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

    private static void GanThamSo(SqlCommand lenh, CongViecDuAn muc)
    {
        // Dùng tham số để dữ liệu nhập không trở thành một phần của câu SQL.
        lenh.Parameters.Add("@ProjectDetailId", SqlDbType.VarChar, 25).Value = muc.MaChiTietDuAn;
        lenh.Parameters.Add("@Name", SqlDbType.NVarChar, 200).Value = muc.Ten;
        lenh.Parameters.Add("@Description", SqlDbType.NVarChar, 2000).Value = muc.MoTa;
        lenh.Parameters.Add("@Type", SqlDbType.NVarChar, 100).Value = muc.Loai;
        lenh.Parameters.Add("@Priority", SqlDbType.NVarChar, 50).Value = muc.DoUuTien;
        lenh.Parameters.Add("@StartDate", SqlDbType.Date).Value = muc.NgayBatDau.Date;
        lenh.Parameters.Add("@Deadline", SqlDbType.Date).Value = muc.HanHoanThanh.Date;
        lenh.Parameters.Add("@CompletedDate", SqlDbType.Date).Value = (object?)muc.NgayHoanThanh?.Date ?? DBNull.Value;
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@EstimatedHours", muc.GioDuKien, 10);
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@CompletionPercentage", muc.PhanTramHoanThanh, 5);
        lenh.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = muc.TrangThai;
        lenh.Parameters.Add("@Notes", SqlDbType.NVarChar, 2000).Value = muc.GhiChu;
    }
}
