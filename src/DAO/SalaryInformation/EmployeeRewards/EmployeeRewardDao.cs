using System.Data;
using DAO.Infrastructure;
using DTO.SalaryInformation.EmployeeRewards;
using Microsoft.Data.SqlClient;

namespace DAO.SalaryInformation.EmployeeRewards;

// Xử lý dữ liệu thưởng của nhân viên cho SalaryInformationService.cs, dùng SalarySql.cs để chạy truy vấn.
public sealed class EmployeeRewardDao
{
    private readonly SalarySql _sql;

    // TƯ DUY: Nhận đối tượng tạo kết nối và khởi tạo DAO cho nhóm lương.
    public EmployeeRewardDao(MyConnection connection_factory)
    {
        // Bước 1: Tạo đối tượng chạy lệnh SQL từ cấu hình được truyền vào.
        _sql = new SalarySql(connection_factory);
    }

    // TƯ DUY: Trả về danh sách khoản thưởng nhân viên đã lưu.
    public Task<List<EmployeeRewardDto>> GetAllAsync()
    {
        // Bước 1: Đọc dữ liệu từ nguồn hiện tại rồi chuyển cho nơi gọi.
        return _sql.ReadAsync(
            """
            SELECT s.Id, s.EmployeeId, s.RewardRuleId, s.ProjectId,
                   s.RewardDate, s.Reason, s.RewardAmount, s.PaymentStatus,
                   e.EmployeeCode + N' - ' + e.FullName AS EmployeeName, r.Name AS RuleName, COALESCE(p.Name, N'') AS ProjectName
            FROM dbo.EmployeeRewards AS s
            JOIN dbo.Employees AS e ON e.Id = s.EmployeeId
            JOIN dbo.RewardRules AS r ON r.Id = s.RewardRuleId
            LEFT JOIN dbo.Projects AS p ON p.Id = s.ProjectId
            ORDER BY s.Id DESC;
            """, ReadItem);
    }

    // TƯ DUY: Nhận dữ liệu khoản thưởng nhân viên, trả về kết quả lưu hoặc báo lỗi.
    public Task<int> SaveAsync(EmployeeRewardDto item)
    {
        // Bước 1: Kiểm tra dữ liệu hoặc chuẩn bị tham số trước khi ghi.
        return _sql.SaveAsync(
            item.Id == 0
                ? """
                INSERT dbo.EmployeeRewards (EmployeeId, RewardRuleId, ProjectId, RewardDate,
                    Reason, RewardAmount, PaymentStatus)
                OUTPUT INSERTED.Id
                VALUES (@EmployeeId, @RewardRuleId, @ProjectId, @RewardDate,
                    @Reason, @RewardAmount, @PaymentStatus);
                """
                : """
                UPDATE dbo.EmployeeRewards
                SET EmployeeId = @EmployeeId, RewardRuleId = @RewardRuleId, ProjectId = @ProjectId,
                    RewardDate = @RewardDate, Reason = @Reason, RewardAmount = @RewardAmount,
                    PaymentStatus = @PaymentStatus
                OUTPUT INSERTED.Id
                WHERE Id = @Id;
                """,
            command => AddParameters(command, item));
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa khoản thưởng nhân viên.
    public Task DeleteAsync(int id)
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        return _sql.DeleteAsync("DELETE dbo.EmployeeRewards WHERE Id = @Id;", id);
    }

    // TƯ DUY: Nhận dòng truy vấn hiện tại và trả về một hồ sơ khoản thưởng nhân viên.
    private static EmployeeRewardDto ReadItem(SqlDataReader reader)
    {
        // Bước 1: Đọc từng cột với kiểu và giá trị mặc định phù hợp.
        return new()
        {
            Id = reader.GetInt32(0),
            EmployeeId = reader.GetInt32(1),
            RewardRuleId = reader.GetInt32(2),
            ProjectId = reader.IsDBNull(3) ? null : reader.GetInt32(3),
            RewardDate = reader.GetDateTime(4),
            Reason = reader.GetString(5),
            RewardAmount = reader.GetDecimal(6),
            PaymentStatus = reader.GetString(7),
            EmployeeName = reader.GetString(8),
            RuleName = reader.GetString(9),
            ProjectName = reader.GetString(10)
        };
    }

    // TƯ DUY: Nhận lệnh SQL và bản ghi, gán tham số theo các cột cần ghi.
    private static void AddParameters(SqlCommand command, EmployeeRewardDto item)
    {
        // Bước 1: Khai báo đúng kiểu dữ liệu và kích thước trước khi chuyển giá trị cho SQL Server.
        command.Parameters.Add("@Id", SqlDbType.Int).Value = item.Id;
        command.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = item.EmployeeId;
        command.Parameters.Add("@RewardRuleId", SqlDbType.Int).Value = item.RewardRuleId;
        command.Parameters.Add("@ProjectId", SqlDbType.Int).Value = (object?)item.ProjectId ?? DBNull.Value;
        command.Parameters.Add("@RewardDate", SqlDbType.Date).Value = item.RewardDate.Date;
        command.Parameters.Add("@Reason", SqlDbType.NVarChar, 500).Value = item.Reason;
        SqlParameterHelper.AddDecimal(command, "@RewardAmount", item.RewardAmount, 18);
        command.Parameters.Add("@PaymentStatus", SqlDbType.NVarChar, 50).Value = item.PaymentStatus;
    }
}
