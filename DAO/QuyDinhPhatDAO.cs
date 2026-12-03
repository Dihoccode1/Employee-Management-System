using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class QuyDinhPhatDAO(MyConnection ket_noi)
{
    private readonly TruyVanLuong sql = new(ket_noi);
    private const string CauDoc = "SELECT PenaltyRule_ID,Name,Description,PenaltyAmount,EffectiveDate FROM dbo.PenaltyRules";
    public Task<string> XemMaTiepTheoAsync() => sql.XemMaTiepTheoAsync("dbo.PenaltyRules_KeySequence", "QDP");
    public Task<List<QuyDinhPhat>> LayDanhSachAsync() => sql.DocAsync(CauDoc + " ORDER BY PenaltyRule_ID;", DocDong);
    public async Task<QuyDinhPhat?> LayTheoMaAsync(string ma)
    {
        var cac_dong = await sql.DocAsync(CauDoc + " WHERE PenaltyRule_ID=@Id;", DocDong,
            lenh => lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = ma);
        return cac_dong.SingleOrDefault();
    }
    public Task<string> LuuAsync(QuyDinhPhat muc) => sql.LuuAsync(string.IsNullOrEmpty(muc.Ma)
        ? """
          INSERT dbo.PenaltyRules (Name,Description,PenaltyAmount,EffectiveDate)
          OUTPUT INSERTED.PenaltyRule_ID VALUES (@Name,@Description,@Amount,@EffectiveDate);
          """
        : """
          UPDATE dbo.PenaltyRules SET Name=@Name,Description=@Description,PenaltyAmount=@Amount,EffectiveDate=@EffectiveDate
          OUTPUT INSERTED.PenaltyRule_ID WHERE PenaltyRule_ID=@Id;
          """, lenh =>
        {
            lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = muc.Ma;
            lenh.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = muc.Ten;
            lenh.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = muc.MoTa;
            HoTroThamSoSQL.ThemThamSoTien(lenh, "@Amount", muc.SoTienPhat, 18);
            lenh.Parameters.Add("@EffectiveDate", SqlDbType.Date).Value = muc.NgayHieuLuc.Date;
        });
    public Task XoaAsync(string ma) => sql.XoaAsync("DELETE dbo.PenaltyRules WHERE PenaltyRule_ID=@Id;", ma);
    private static QuyDinhPhat DocDong(SqlDataReader doc) => new()
    {
        Ma = doc.GetString(0), Ten = doc.GetString(1), MoTa = doc.GetString(2),
        SoTienPhat = doc.GetDecimal(3), NgayHieuLuc = doc.GetDateTime(4)
    };
}
