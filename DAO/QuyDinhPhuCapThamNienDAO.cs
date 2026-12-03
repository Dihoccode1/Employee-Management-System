using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class QuyDinhPhuCapThamNienDAO(MyConnection ket_noi_bo_tao)
{
    public Task<string> XemMaTiepTheoAsync() => _sql.XemMaTiepTheoAsync("dbo.SeniorityAllowanceRules_KeySequence", "QDPC");

    private readonly TruyVanLuong _sql = new(ket_noi_bo_tao);

    public Task<List<QuyDinhPhuCapThamNien>> LayDanhSachAsync() => _sql.DocAsync(
        """
        SELECT s.AllowanceRule_ID, s.Name, s.Description, s.MinimumWorkDays,
               s.EligibilityConditions, s.AllowanceAmount
        FROM dbo.SeniorityAllowanceRules AS s
        ORDER BY s.AllowanceRule_ID DESC;
        """, DocMotDong);

    public Task<string> LuuAsync(QuyDinhPhuCapThamNien muc) => _sql.LuuAsync(
        string.IsNullOrEmpty(muc.Ma)
            ? """
            INSERT dbo.SeniorityAllowanceRules (Name, Description, MinimumWorkDays, EligibilityConditions,
                AllowanceAmount)
            OUTPUT INSERTED.AllowanceRule_ID
            VALUES (@Name, @Description, @MinimumWorkDays, @EligibilityConditions,
                @AllowanceAmount);
            """
            : """
            UPDATE dbo.SeniorityAllowanceRules
            SET Name = @Name, Description = @Description, MinimumWorkDays = @MinimumWorkDays,
                EligibilityConditions = @EligibilityConditions, AllowanceAmount = @AllowanceAmount
            OUTPUT INSERTED.AllowanceRule_ID
            WHERE AllowanceRule_ID = @Id;
            """,
        lenh => GanThamSo(lenh, muc));

    public Task XoaAsync(string id) => _sql.XoaAsync("DELETE dbo.SeniorityAllowanceRules WHERE AllowanceRule_ID = @Id;", id);

    private static QuyDinhPhuCapThamNien DocMotDong(SqlDataReader bo_doc) => new()
    {
        Ma = bo_doc.GetString(0),
        Ten = bo_doc.GetString(1),
        MoTa = bo_doc.GetString(2),
        NgayCongToiThieu = bo_doc.GetDecimal(3),
        DieuKienHuong = bo_doc.GetString(4),
        SoTienPhuCap = bo_doc.GetDecimal(5)
    };

    private static void GanThamSo(SqlCommand lenh, QuyDinhPhuCapThamNien muc)
    {
        lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = muc.Ma;
        lenh.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = muc.Ten;
        lenh.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = muc.MoTa;
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@MinimumWorkDays", muc.NgayCongToiThieu, 5);
        lenh.Parameters.Add("@EligibilityConditions", SqlDbType.NVarChar, 500).Value = muc.DieuKienHuong;
        HoTroThamSoSQL.ThemThamSoTien(lenh, "@AllowanceAmount", muc.SoTienPhuCap, 18);
    }
}
