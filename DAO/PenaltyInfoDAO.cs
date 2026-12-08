using System.Data;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace DAO;

// Thông tin phạt nằm trong Payroll: cập nhật trực tiếp để app, web và báo cáo cùng đọc một nguồn.
public sealed class PenaltyInfoDAO(MyConnection connection)
{
    private readonly SalarySql sql = new(connection);

    public Task<List<PenaltyInfo>> GetPayrollAsync() => sql.ReadAsync("""
        SELECT p.Payroll_ID,p.Employee_ID,e.FullName,p.SalaryMonth,p.SalaryYear,
               p.PenaltyRule_ID,COALESCE(r.Name,N''),p.Penalty,COALESCE(p.PenaltyReason,N''),p.NetSalary,p.Status
        FROM dbo.BangLuong p
        JOIN dbo.NhanVien e ON e.Employee_ID=p.Employee_ID
        LEFT JOIN dbo.QuyDinhPhat r ON r.PenaltyRule_ID=p.PenaltyRule_ID
        ORDER BY p.SalaryYear DESC,p.SalaryMonth DESC,p.Employee_ID;
        """, doc => new PenaltyInfo
        {
            Id = doc.GetString(0), EmployeeId = doc.GetString(1), EmployeeName = doc.GetString(2),
            Month = doc.GetInt32(3), Year = doc.GetInt32(4),
            PenaltyRuleId = doc.IsDBNull(5) ? null : doc.GetString(5), RuleName = doc.GetString(6),
            PenaltyAmount = doc.GetDecimal(7), Reason = doc.GetString(8),
            NetSalary = doc.GetDecimal(9), Status = doc.GetString(10)
        });

    // Chỉ đổi phần phạt và bù chênh lệch thực nhận; giữ nguyên các khoản lương/thưởng đã lưu.
    // So sánh bản gốc để không ghi đè nếu người khác vừa sửa cùng kỳ lương.
    public Task<string> SaveAsync(PenaltyInfo original_record, decimal amount, string reason, PenaltyRule? rule) =>
        sql.SaveAsync("""
            UPDATE p SET Penalty=@Amount,PenaltyReason=@Reason,PenaltyRule_ID=@RuleId,
                NetSalary=p.NetSalary+p.Penalty-@Amount,
                SourceDetailsJson=CASE WHEN p.SourceDetailsJson IS NULL THEN NULL
                    ELSE JSON_MODIFY(JSON_MODIFY(p.SourceDetailsJson,'$.QuyDinhPhat',NULL),
                        '$.PenaltyRule',JSON_QUERY(@RuleJson)) END
            OUTPUT INSERTED.Payroll_ID
            FROM dbo.BangLuong p
            WHERE p.Payroll_ID=@Id AND p.Employee_ID=@EmployeeId
                AND p.SalaryMonth=@Month AND p.SalaryYear=@Year AND p.Status=@Status
                AND p.Penalty=@OldAmount AND p.NetSalary=@OldNet
                AND COALESCE(p.PenaltyReason,N'')=@OldReason
                AND COALESCE(p.PenaltyRule_ID,'')=@OldRule
                AND p.NetSalary+p.Penalty-@Amount BETWEEN 0 AND 9999999999999999.99
                AND (@RuleId IS NULL OR EXISTS (
                    SELECT 1 FROM dbo.QuyDinhPhat r WHERE r.PenaltyRule_ID=@RuleId
                    AND r.EffectiveDate<=EOMONTH(DATEFROMPARTS(p.SalaryYear,p.SalaryMonth,1))));
            """, command =>
        {
            command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = original_record.Id;
            command.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = original_record.EmployeeId;
            command.Parameters.Add("@Month", SqlDbType.Int).Value = original_record.Month;
            command.Parameters.Add("@Year", SqlDbType.Int).Value = original_record.Year;
            command.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = original_record.Status;
            SqlParameterHelper.AddDecimal(command, "@Amount", amount, 18);
            SqlParameterHelper.AddDecimal(command, "@OldAmount", original_record.PenaltyAmount, 18);
            SqlParameterHelper.AddDecimal(command, "@OldNet", original_record.NetSalary, 18);
            command.Parameters.Add("@Reason", SqlDbType.NVarChar, 500).Value = reason;
            command.Parameters.Add("@OldReason", SqlDbType.NVarChar, 500).Value = original_record.Reason;
            command.Parameters.Add("@OldRule", SqlDbType.VarChar, 25).Value = original_record.PenaltyRuleId ?? "";
            command.Parameters.Add("@RuleId", SqlDbType.VarChar, 25).Value = (object?)rule?.Id ?? DBNull.Value;
            command.Parameters.Add("@RuleJson", SqlDbType.NVarChar, -1).Value =
                rule is null ? DBNull.Value : JsonSerializer.Serialize(rule);
        });
}
