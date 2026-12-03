using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class ChiTietDuAnDAO : IChiTietDuAnDAO
{
    private readonly MyConnection _bo_tao_ket_noi;

    public ChiTietDuAnDAO(MyConnection bo_tao_ket_noi)
    {
        _bo_tao_ket_noi = bo_tao_ket_noi;
    }

    // Chỉ đọc mã kế tiếp; SQL Server vẫn sinh mã chính thức lúc INSERT.
    public async Task<string> XemMaTiepTheoAsync()
    {
        using var ket_noi = _bo_tao_ket_noi.TaoKetNoi();
        await ket_noi.OpenAsync();
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            SELECT 'CTDA' + FORMAT(
                CASE WHEN last_used_value IS NULL THEN CONVERT(bigint, start_value)
                     ELSE CONVERT(bigint, current_value) + CONVERT(bigint, increment) END, '000')
            FROM sys.sequences WHERE object_id = OBJECT_ID(N'dbo.ProjectDetails_KeySequence');
            """;
        return await lenh.ExecuteScalarAsync() as string
            ?? throw new InvalidOperationException("Không tìm thấy bộ sinh mã chi tiết dự án trong database.");
    }

    public async Task<List<ChiTietDuAn>> LayDanhSachAsync()
    {
        var cac_muc = new List<ChiTietDuAn>();
        using var ket_noi = _bo_tao_ket_noi.TaoKetNoi();
        await ket_noi.OpenAsync();
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            SELECT d.ProjectDetail_ID,
                   d.Project_ID,
                   d.CompletionPercentage,
                   d.Status,
                   d.Allowance,
                   d.Bonus,
                   p.Name AS ProjectName
            FROM dbo.ProjectDetails d
            JOIN dbo.Projects p ON p.Project_ID = d.Project_ID
            ORDER BY d.ProjectDetail_ID DESC;
            """;
        using var bo_doc = await lenh.ExecuteReaderAsync();
        while (await bo_doc.ReadAsync())
        {
            cac_muc.Add(new ChiTietDuAn
            {
                Ma = bo_doc.GetString(bo_doc.GetOrdinal("ProjectDetail_ID")),
                MaDuAn = bo_doc.GetString(bo_doc.GetOrdinal("Project_ID")),
                PhanTramHoanThanh = bo_doc.GetDecimal(bo_doc.GetOrdinal("CompletionPercentage")),
                TrangThai = bo_doc.GetString(bo_doc.GetOrdinal("Status")),
                PhuCap = bo_doc.GetDecimal(bo_doc.GetOrdinal("Allowance")),
                Thuong = bo_doc.GetDecimal(bo_doc.GetOrdinal("Bonus")),
                TenDuAn = bo_doc.GetString(bo_doc.GetOrdinal("ProjectName")),
            });
        }
        return cac_muc;
    }

    public async Task<string> ThemAsync(ChiTietDuAn muc)
    {
        using var ket_noi = _bo_tao_ket_noi.TaoKetNoi();
        await ket_noi.OpenAsync();
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            INSERT INTO dbo.ProjectDetails
                (Project_ID,
                 CompletionPercentage,
                 Status,
                 Allowance,
                 Bonus)
            OUTPUT INSERTED.ProjectDetail_ID
            VALUES
                (@ProjectId,
                 @CompletionPercentage,
                 @Status,
                 @Allowance,
                 @Bonus);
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

    public async Task SuaAsync(ChiTietDuAn muc)
    {
        using var ket_noi = _bo_tao_ket_noi.TaoKetNoi();
        await ket_noi.OpenAsync();
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            UPDATE dbo.ProjectDetails
            SET Project_ID = @ProjectId,
                CompletionPercentage = @CompletionPercentage,
                Status = @Status,
                Allowance = @Allowance,
                Bonus = @Bonus
            WHERE ProjectDetail_ID = @Id;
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
        lenh.CommandText = "DELETE FROM dbo.ProjectDetails WHERE ProjectDetail_ID = @Id;";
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

    private static void GanThamSo(SqlCommand lenh, ChiTietDuAn muc)
    {
        // Dùng tham số để dữ liệu nhập không trở thành một phần của câu SQL.
        lenh.Parameters.Add("@ProjectId", SqlDbType.VarChar, 25).Value = muc.MaDuAn;
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@CompletionPercentage", muc.PhanTramHoanThanh, 5);
        lenh.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = muc.TrangThai;
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@Allowance", muc.PhuCap, 18);
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@Bonus", muc.Thuong, 18);
    }
}
