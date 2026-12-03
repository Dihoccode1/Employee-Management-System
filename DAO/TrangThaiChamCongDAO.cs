using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

// DAO riêng cho bảng trạng thái; mọi kết nối đều được tạo bởi MyConnection.
public sealed class TrangThaiChamCongDAO(MyConnection ket_noi_bo_tao)
{
    public Task<string> XemMaTiepTheoAsync() => new TruyVanLuong(ket_noi_bo_tao).XemMaTiepTheoAsync("dbo.AttendanceStatuses_KeySequence", "TTCC");

    public async Task<List<TrangThaiChamCong>> LayDanhSachAsync()
    {
        using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync();
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            SELECT AttendanceStatus_ID, AttendanceStatus, Description
            FROM dbo.AttendanceStatuses
            ORDER BY AttendanceStatus, AttendanceStatus_ID;
            """;

        var cac_trang_thai = new List<TrangThaiChamCong>();
        using var bo_doc = await lenh.ExecuteReaderAsync();
        while (await bo_doc.ReadAsync())
        {
            cac_trang_thai.Add(new TrangThaiChamCong
            {
                Ma = bo_doc.GetString(0),
                ChamCongTrangThai = bo_doc.GetString(1),
                MoTa = bo_doc.GetString(2)
            });
        }

        return cac_trang_thai;
    }

    public async Task<string> LuuAsync(string trang_thai_ma, string trang_thai_ten, string mo_ta)
    {
        using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync();
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = string.IsNullOrEmpty(trang_thai_ma)
            ? """
                INSERT dbo.AttendanceStatuses (AttendanceStatus, Description)
                OUTPUT INSERTED.AttendanceStatus_ID
                VALUES (@Name, @Description);
                """
            : """
                UPDATE dbo.AttendanceStatuses
                SET AttendanceStatus = @Name, Description = @Description
                OUTPUT INSERTED.AttendanceStatus_ID
                WHERE AttendanceStatus_ID = @Id;
                """;

        lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = trang_thai_ma;
        lenh.Parameters.Add("@Name", SqlDbType.NVarChar, 50).Value = trang_thai_ten;
        lenh.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = mo_ta;
        return await LuuAsync(lenh);
    }

    public Task XoaAsync(string trang_thai_ma) =>
        XoaAsync("DELETE FROM dbo.AttendanceStatuses WHERE AttendanceStatus_ID = @Id;", trang_thai_ma);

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
