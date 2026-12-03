using System.Data;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace DAO;

// Thông tin phạt nằm trong Payroll: cập nhật trực tiếp để app, web và báo cáo cùng đọc một nguồn.
public sealed class ThongTinPhatDAO(MyConnection ket_noi)
{
    private readonly TruyVanLuong sql = new(ket_noi);

    public Task<List<ThongTinPhat>> LayBangLuongAsync() => sql.DocAsync("""
        SELECT p.Payroll_ID,p.Employee_ID,e.FullName,p.SalaryMonth,p.SalaryYear,
               p.PenaltyRule_ID,COALESCE(r.Name,N''),p.Penalty,COALESCE(p.PenaltyReason,N''),p.NetSalary,p.Status
        FROM dbo.Payroll p
        JOIN dbo.Employees e ON e.Employee_ID=p.Employee_ID
        LEFT JOIN dbo.PenaltyRules r ON r.PenaltyRule_ID=p.PenaltyRule_ID
        ORDER BY p.SalaryYear DESC,p.SalaryMonth DESC,p.Employee_ID;
        """, doc => new ThongTinPhat
        {
            Ma = doc.GetString(0), MaNhanVien = doc.GetString(1), TenNhanVien = doc.GetString(2),
            Thang = doc.GetInt32(3), Nam = doc.GetInt32(4),
            MaQuyDinhPhat = doc.IsDBNull(5) ? null : doc.GetString(5), QuyDinhTen = doc.GetString(6),
            SoTienPhat = doc.GetDecimal(7), LyDo = doc.GetString(8),
            LuongThucNhan = doc.GetDecimal(9), TrangThai = doc.GetString(10)
        });

    // Chỉ đổi phần phạt và bù chênh lệch thực nhận; giữ nguyên các khoản lương/thưởng đã lưu.
    // So sánh bản gốc để không ghi đè nếu người khác vừa sửa cùng kỳ lương.
    public Task<string> LuuAsync(ThongTinPhat ban_goc, decimal so_tien, string ly_do, QuyDinhPhat? quy_dinh) =>
        sql.LuuAsync("""
            UPDATE p SET Penalty=@Amount,PenaltyReason=@Reason,PenaltyRule_ID=@RuleId,
                NetSalary=p.NetSalary+p.Penalty-@Amount,
                SourceDetailsJson=CASE WHEN p.SourceDetailsJson IS NULL THEN NULL
                    ELSE JSON_MODIFY(p.SourceDetailsJson,'$.QuyDinhPhat',JSON_QUERY(@RuleJson)) END
            OUTPUT INSERTED.Payroll_ID
            FROM dbo.Payroll p
            WHERE p.Payroll_ID=@Id AND p.Employee_ID=@EmployeeId
                AND p.SalaryMonth=@Month AND p.SalaryYear=@Year AND p.Status=@Status
                AND p.Penalty=@OldAmount AND p.NetSalary=@OldNet
                AND COALESCE(p.PenaltyReason,N'')=@OldReason
                AND COALESCE(p.PenaltyRule_ID,'')=@OldRule
                AND p.NetSalary+p.Penalty-@Amount BETWEEN 0 AND 9999999999999999.99
                AND (@RuleId IS NULL OR EXISTS (
                    SELECT 1 FROM dbo.PenaltyRules r WHERE r.PenaltyRule_ID=@RuleId
                    AND r.EffectiveDate<=EOMONTH(DATEFROMPARTS(p.SalaryYear,p.SalaryMonth,1))));
            """, lenh =>
        {
            lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = ban_goc.Ma;
            lenh.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = ban_goc.MaNhanVien;
            lenh.Parameters.Add("@Month", SqlDbType.Int).Value = ban_goc.Thang;
            lenh.Parameters.Add("@Year", SqlDbType.Int).Value = ban_goc.Nam;
            lenh.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = ban_goc.TrangThai;
            HoTroThamSoSQL.ThemThamSoTien(lenh, "@Amount", so_tien, 18);
            HoTroThamSoSQL.ThemThamSoTien(lenh, "@OldAmount", ban_goc.SoTienPhat, 18);
            HoTroThamSoSQL.ThemThamSoTien(lenh, "@OldNet", ban_goc.LuongThucNhan, 18);
            lenh.Parameters.Add("@Reason", SqlDbType.NVarChar, 500).Value = ly_do;
            lenh.Parameters.Add("@OldReason", SqlDbType.NVarChar, 500).Value = ban_goc.LyDo;
            lenh.Parameters.Add("@OldRule", SqlDbType.VarChar, 25).Value = ban_goc.MaQuyDinhPhat ?? "";
            lenh.Parameters.Add("@RuleId", SqlDbType.VarChar, 25).Value = (object?)quy_dinh?.Ma ?? DBNull.Value;
            lenh.Parameters.Add("@RuleJson", SqlDbType.NVarChar, -1).Value =
                quy_dinh is null ? DBNull.Value : JsonSerializer.Serialize(quy_dinh);
        });
}
