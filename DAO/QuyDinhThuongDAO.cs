using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class QuyDinhThuongDAO(MyConnection ket_noi_bo_tao)
{
    public Task<string> XemMaTiepTheoAsync() => _sql.XemMaTiepTheoAsync("dbo.RewardRules_KeySequence", "QDT");

    private readonly TruyVanLuong _sql = new(ket_noi_bo_tao);

    public Task<List<QuyDinhThuong>> LayDanhSachAsync() => _sql.DocAsync(
        """
        SELECT s.RewardRule_ID, s.Name, s.Description, s.MinimumWorkDays,
               s.RewardConditions, s.RewardAmount, s.EffectiveDate
        FROM dbo.RewardRules AS s
        ORDER BY s.RewardRule_ID DESC;
        """, DocMotDong);

    public Task<string> LuuAsync(QuyDinhThuong muc) => _sql.LuuAsync(
        string.IsNullOrEmpty(muc.Ma)
            ? """
            INSERT dbo.RewardRules (Name, Description, MinimumWorkDays, RewardConditions,
                RewardAmount, EffectiveDate)
            OUTPUT INSERTED.RewardRule_ID
            VALUES (@Name, @Description, @MinimumWorkDays, @RewardConditions,
                @RewardAmount, @EffectiveDate);
            """
            : """
            UPDATE dbo.RewardRules
            SET Name = @Name, Description = @Description, MinimumWorkDays = @MinimumWorkDays,
                RewardConditions = @RewardConditions, RewardAmount = @RewardAmount, EffectiveDate = @EffectiveDate
            OUTPUT INSERTED.RewardRule_ID
            WHERE RewardRule_ID = @Id;
            """,
        lenh => GanThamSo(lenh, muc));

    public Task XoaAsync(string id) => _sql.XoaAsync("DELETE dbo.RewardRules WHERE RewardRule_ID = @Id;", id);

    private static QuyDinhThuong DocMotDong(SqlDataReader bo_doc) => new()
    {
        Ma = bo_doc.GetString(0),
        Ten = bo_doc.GetString(1),
        MoTa = bo_doc.GetString(2),
        NgayCongToiThieu = bo_doc.GetDecimal(3),
        DieuKienThuong = bo_doc.GetString(4),
        SoTienThuong = bo_doc.GetDecimal(5),
        NgayHieuLuc = bo_doc.GetDateTime(6)
    };

    private static void GanThamSo(SqlCommand lenh, QuyDinhThuong muc)
    {
        lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = muc.Ma;
        lenh.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = muc.Ten;
        lenh.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = muc.MoTa;
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@MinimumWorkDays", muc.NgayCongToiThieu, 5);
        lenh.Parameters.Add("@RewardConditions", SqlDbType.NVarChar, 500).Value = muc.DieuKienThuong;
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@RewardAmount", muc.SoTienThuong, 18);
        lenh.Parameters.Add("@EffectiveDate", SqlDbType.Date).Value = muc.NgayHieuLuc.Date;
    }
}
