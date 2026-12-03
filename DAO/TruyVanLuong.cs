using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

// Chỉ nhận câu SQL cố định từ DAO. Mọi giá trị người dùng đều truyền bằng tham số.
internal sealed class TruyVanLuong(MyConnection ket_noi_bo_tao)
{
    // Chỉ xem số kế tiếp, không tiêu thụ sequence và không nhận câu SQL từ GUI.
    public async Task<string> XemMaTiepTheoAsync(string day_so_ten, string tien_to)
    {
        var cac_ma = await DocAsync("""
            SELECT @Prefix + FORMAT(
                CASE WHEN last_used_value IS NULL THEN CONVERT(bigint, start_value)
                     ELSE CONVERT(bigint, current_value) + CONVERT(bigint, increment) END, '000')
            FROM sys.sequences WHERE object_id = OBJECT_ID(@SequenceName);
            """, bo_doc => bo_doc.GetString(0), lenh =>
        {
            lenh.Parameters.Add("@Prefix", SqlDbType.NVarChar, 25).Value = tien_to;
            lenh.Parameters.Add("@SequenceName", SqlDbType.NVarChar, 128).Value = day_so_ten;
        });
        return cac_ma.FirstOrDefault() ?? throw new InvalidOperationException($"Không tìm thấy bộ sinh mã {tien_to} trong database.");
    }

    public async Task<List<T>> DocAsync<T>(string sql, Func<SqlDataReader, T> doc_muc,
        Action<SqlCommand>? lien_ket = null)
    {
        var cac_muc = new List<T>();
        await using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync();
        await using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = sql;
        lien_ket?.Invoke(lenh);

        await using var bo_doc = await lenh.ExecuteReaderAsync();
        while (await bo_doc.ReadAsync())
            cac_muc.Add(doc_muc(bo_doc));

        return cac_muc;
    }

    public async Task<string> LuuAsync(string sql, Action<SqlCommand> lien_ket)
    {
        await using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync();
        await using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = sql;
        lien_ket(lenh);

        try
        {
            if (await lenh.ExecuteScalarAsync() is string da_luu_ma)
                return da_luu_ma;

            throw new InvalidOperationException("Bản ghi đã thay đổi. Hãy tải lại danh sách.");
        }
        catch (SqlException ngoai_le)
        {
            throw HoTroThamSoSQL.TaoLoiGhiDuLieu(ngoai_le);
        }
    }

    public async Task XoaAsync(string sql, string id)
    {
        await using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync();
        await using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = sql;
        lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = id;

        try
        {
            if (await lenh.ExecuteNonQueryAsync() == 0)
                throw new InvalidOperationException("Không tìm thấy bản ghi cần xóa.");
        }
        catch (SqlException ngoai_le) when (ngoai_le.Number == 547)
        {
            throw new InvalidOperationException("Không thể xóa vì vẫn còn dữ liệu liên quan.", ngoai_le);
        }
    }
}
