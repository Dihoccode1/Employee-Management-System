using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class DuAnDAO : IDuAnDAO
{
    private readonly MyConnection _bo_tao_ket_noi;

    public DuAnDAO(MyConnection bo_tao_ket_noi)
    {
        _bo_tao_ket_noi = bo_tao_ket_noi;
    }

    // Chỉ xem mã kế tiếp, không gọi NEXT VALUE FOR để tránh tiêu thụ mã.
    public async Task<string> XemMaTiepTheoAsync()
    {
        using var ket_noi = _bo_tao_ket_noi.TaoKetNoi();
        await ket_noi.OpenAsync();
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            SELECT 'DA' + FORMAT(
                CASE WHEN last_used_value IS NULL THEN CONVERT(bigint, start_value)
                     ELSE CONVERT(bigint, current_value) + CONVERT(bigint, increment) END, '000')
            FROM sys.sequences WHERE object_id = OBJECT_ID(N'dbo.Projects_KeySequence');
            """;
        return await lenh.ExecuteScalarAsync() as string
            ?? throw new InvalidOperationException("Không tìm thấy bộ sinh mã dự án trong database.");
    }

    public async Task<List<DuAn>> LayDanhSachAsync()
    {
        var cac_muc = new List<DuAn>();
        using var ket_noi = _bo_tao_ket_noi.TaoKetNoi();
        await ket_noi.OpenAsync();
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            SELECT p.Project_ID,
                   p.Name,
                   p.StartDate,
                   p.EndDate,
                   p.Deadline,
                   p.Description,
                   p.Budget,
                   p.Department_ID,
                   p.Manager_ID,
                   p.Status,
                   d.Name AS DepartmentName,
                   e.FullName AS ManagerName
            FROM dbo.Projects p
            JOIN dbo.Departments d ON d.Department_ID = p.Department_ID
            JOIN dbo.Employees e ON e.Employee_ID = p.Manager_ID
            ORDER BY p.Project_ID DESC;
            """;
        using var bo_doc = await lenh.ExecuteReaderAsync();
        while (await bo_doc.ReadAsync())
        {
            cac_muc.Add(new DuAn
            {
                Ma = bo_doc.GetString(bo_doc.GetOrdinal("Project_ID")),
                Ten = bo_doc.GetString(bo_doc.GetOrdinal("Name")),
                NgayBatDau = bo_doc.GetDateTime(bo_doc.GetOrdinal("StartDate")),
                NgayKetThuc = bo_doc.IsDBNull(bo_doc.GetOrdinal("EndDate")) ? null : bo_doc.GetDateTime(bo_doc.GetOrdinal("EndDate")),
                HanHoanThanh = bo_doc.GetDateTime(bo_doc.GetOrdinal("Deadline")),
                MoTa = bo_doc.GetString(bo_doc.GetOrdinal("Description")),
                NganSach = bo_doc.GetDecimal(bo_doc.GetOrdinal("Budget")),
                MaPhongBan = bo_doc.GetString(bo_doc.GetOrdinal("Department_ID")),
                QuanLyMa = bo_doc.GetString(bo_doc.GetOrdinal("Manager_ID")),
                TrangThai = bo_doc.GetString(bo_doc.GetOrdinal("Status")),
                TenPhongBan = bo_doc.GetString(bo_doc.GetOrdinal("DepartmentName")),
                TenQuanLy = bo_doc.GetString(bo_doc.GetOrdinal("ManagerName")),
            });
        }
        return cac_muc;
    }

    public async Task<string> ThemAsync(DuAn muc)
    {
        using var ket_noi = _bo_tao_ket_noi.TaoKetNoi();
        await ket_noi.OpenAsync();
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            INSERT INTO dbo.Projects
                (Name,
                 StartDate,
                 EndDate,
                 Deadline,
                 Description,
                 Budget,
                 Department_ID,
                 Manager_ID,
                 Status)
            OUTPUT INSERTED.Project_ID
            VALUES
                (@Name,
                 @StartDate,
                 @EndDate,
                 @Deadline,
                 @Description,
                 @Budget,
                 @DepartmentId,
                 @ManagerId,
                 @Status);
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

    public async Task SuaAsync(DuAn muc)
    {
        using var ket_noi = _bo_tao_ket_noi.TaoKetNoi();
        await ket_noi.OpenAsync();
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            UPDATE dbo.Projects
            SET Name = @Name,
                StartDate = @StartDate,
                EndDate = @EndDate,
                Deadline = @Deadline,
                Description = @Description,
                Budget = @Budget,
                Department_ID = @DepartmentId,
                Manager_ID = @ManagerId,
                Status = @Status
            WHERE Project_ID = @Id;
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
        lenh.CommandText = "DELETE FROM dbo.Projects WHERE Project_ID = @Id;";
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

    private static void GanThamSo(SqlCommand lenh, DuAn muc)
    {
        // Dùng tham số để dữ liệu nhập không trở thành một phần của câu SQL.
        lenh.Parameters.Add("@Name", SqlDbType.NVarChar, 200).Value = muc.Ten;
        lenh.Parameters.Add("@StartDate", SqlDbType.Date).Value = muc.NgayBatDau.Date;
        lenh.Parameters.Add("@EndDate", SqlDbType.Date).Value = (object?)muc.NgayKetThuc?.Date ?? DBNull.Value;
        lenh.Parameters.Add("@Deadline", SqlDbType.Date).Value = muc.HanHoanThanh.Date;
        lenh.Parameters.Add("@Description", SqlDbType.NVarChar, 2000).Value = muc.MoTa;
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@Budget", muc.NganSach, 18);
        lenh.Parameters.Add("@DepartmentId", SqlDbType.VarChar, 25).Value = muc.MaPhongBan;
        lenh.Parameters.Add("@ManagerId", SqlDbType.VarChar, 25).Value = muc.QuanLyMa;
        lenh.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = muc.TrangThai;
    }
}
