using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class PhongBanDAO(MyConnection ket_noi_bo_tao)
{
    // Xem mã sẽ sinh, không tiêu thụ sequence khi người dùng chuyển chế độ hoặc làm mới.
    public async Task<string> XemMaTiepTheoAsync(CancellationToken huy_ma_hieu = default)
    {
        using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync(huy_ma_hieu);
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            SELECT 'PB' + FORMAT(
                CASE WHEN last_used_value IS NULL THEN CONVERT(bigint, start_value)
                     ELSE CONVERT(bigint, current_value) + CONVERT(bigint, increment) END, '000')
            FROM sys.sequences
            WHERE object_id = OBJECT_ID(N'dbo.Departments_KeySequence');
            """;
        var ma_tiep_theo = await lenh.ExecuteScalarAsync(huy_ma_hieu) as string;
        if (string.IsNullOrWhiteSpace(ma_tiep_theo))
            throw new InvalidOperationException("Không đọc được bộ sinh mã phòng ban. Hãy kiểm tra cấu trúc database hiện tại.");
        return ma_tiep_theo;
    }

    public async Task<List<PhongBan>> LayDanhSachAsync(CancellationToken huy_ma_hieu = default)
    {
        using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync(huy_ma_hieu);
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = "SELECT t.* FROM dbo.Departments t  ORDER BY t.Department_ID;";
        var cac_muc = new List<PhongBan>();
        using var bo_doc = await lenh.ExecuteReaderAsync(huy_ma_hieu);
        while (await bo_doc.ReadAsync(huy_ma_hieu))
            cac_muc.Add(new PhongBan
            {
                Ma = bo_doc.GetString(bo_doc.GetOrdinal("Department_ID")),
                Ten = bo_doc.GetString(bo_doc.GetOrdinal("Name")),
                MoTa = bo_doc.GetString(bo_doc.GetOrdinal("Description"))
            });
        return cac_muc;
    }

    public async Task<bool> TonTaiAsync(string id, CancellationToken huy_ma_hieu = default)
    {
        using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync(huy_ma_hieu);
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = "SELECT COUNT(*) FROM dbo.Departments WHERE Department_ID=@Id;";
        lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = id;
        return Convert.ToInt32(await lenh.ExecuteScalarAsync(huy_ma_hieu)) > 0;
    }

    public Task<string> ThemAsync(PhongBan muc, CancellationToken huy_ma_hieu = default) => LuuAsync(muc, true, huy_ma_hieu);
    public async Task SuaAsync(PhongBan muc, CancellationToken huy_ma_hieu = default) => await LuuAsync(muc, false, huy_ma_hieu);

    private async Task<string> LuuAsync(PhongBan muc, bool la_moi, CancellationToken huy_ma_hieu)
    {
        using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync(huy_ma_hieu);
        using var giao_dich = ket_noi.BeginTransaction();
        using var lenh = ket_noi.CreateCommand();
        lenh.Transaction = giao_dich;
        lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = muc.Ma;
        GanThamSo(lenh, muc);
        lenh.CommandText = la_moi
            ? """
              INSERT dbo.Departments(Name, Description) OUTPUT INSERTED.Department_ID VALUES(@Name, @Description);

              """
            : """
              UPDATE dbo.Departments SET Name=@Name, Description=@Description WHERE Department_ID=@Id;
              IF @@ROWCOUNT=0 THROW 50002,N'Không tìm thấy bản ghi cần cập nhật.',1;

              SELECT @Id;
              """;
        try
        {
            string da_luu_ma = (string)(await lenh.ExecuteScalarAsync(huy_ma_hieu))!;
            await giao_dich.CommitAsync(huy_ma_hieu);
            muc.Ma = da_luu_ma;
            return da_luu_ma;
        }
        catch (SqlException ngoai_le)
        {
            await giao_dich.RollbackAsync(huy_ma_hieu);
            throw HoTroThamSoNhanSu.TaoLoiGhiDuLieu(ngoai_le);
        }
    }

    public async Task XoaAsync(string id, CancellationToken huy_ma_hieu = default)
    {
        using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync(huy_ma_hieu);
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = "DELETE dbo.Departments WHERE Department_ID=@Id;";
        lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = id;
        try
        {
            if (await lenh.ExecuteNonQueryAsync(huy_ma_hieu) == 0)
                throw new InvalidOperationException("Không tìm thấy bản ghi cần xóa.");
        }
        catch (SqlException ngoai_le) { throw HoTroThamSoNhanSu.TaoLoiGhiDuLieu(ngoai_le); }
    }

    private static void GanThamSo(SqlCommand lenh, PhongBan muc)
    {
        lenh.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = muc.Ten;
        lenh.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = muc.MoTa;
    }
}
