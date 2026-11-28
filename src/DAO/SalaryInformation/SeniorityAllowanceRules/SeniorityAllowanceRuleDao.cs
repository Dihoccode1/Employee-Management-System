using System.Data;
using DAO.Infrastructure;
using DTO.SalaryInformation.SeniorityAllowanceRules;
using Microsoft.Data.SqlClient;

namespace DAO.SalaryInformation.SeniorityAllowanceRules;

// Xử lý dữ liệu quy định phụ cấp thâm niên cho SalaryInformationService.cs, dùng SalarySql.cs để chạy truy vấn.
public sealed class SeniorityAllowanceRuleDao
{
    private readonly SalarySql _sql;

    // TƯ DUY: Nhận đối tượng tạo kết nối và khởi tạo DAO cho nhóm lương.
    public SeniorityAllowanceRuleDao(MyConnection connection_factory)
    {
        // Bước 1: Tạo đối tượng chạy lệnh SQL từ cấu hình được truyền vào.
        _sql = new SalarySql(connection_factory);
    }

    // TƯ DUY: Trả về danh sách quy định phụ cấp thâm niên đã lưu.
    public Task<List<SeniorityAllowanceRuleDto>> GetAllAsync()
    {
        // Bước 1: Đọc dữ liệu từ nguồn hiện tại rồi chuyển cho nơi gọi.
        return _sql.ReadAsync(
            """
            SELECT s.Id, s.Name, s.Description, s.MinimumWorkDays,
                   s.EligibilityConditions, s.AllowanceAmount
            FROM dbo.SeniorityAllowanceRules AS s
            ORDER BY s.Id DESC;
            """, ReadItem);
    }

    // TƯ DUY: Nhận dữ liệu quy định phụ cấp thâm niên, trả về kết quả lưu hoặc báo lỗi.
    public Task<int> SaveAsync(SeniorityAllowanceRuleDto item)
    {
        // Bước 1: Kiểm tra dữ liệu hoặc chuẩn bị tham số trước khi ghi.
        return _sql.SaveAsync(
            item.Id == 0
                ? """
                INSERT dbo.SeniorityAllowanceRules (Name, Description, MinimumWorkDays, EligibilityConditions,
                    AllowanceAmount)
                OUTPUT INSERTED.Id
                VALUES (@Name, @Description, @MinimumWorkDays, @EligibilityConditions,
                    @AllowanceAmount);
                """
                : """
                UPDATE dbo.SeniorityAllowanceRules
                SET Name = @Name, Description = @Description, MinimumWorkDays = @MinimumWorkDays,
                    EligibilityConditions = @EligibilityConditions, AllowanceAmount = @AllowanceAmount
                OUTPUT INSERTED.Id
                WHERE Id = @Id;
                """,
            command => AddParameters(command, item));
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa quy định phụ cấp thâm niên.
    public Task DeleteAsync(int id)
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        return _sql.DeleteAsync("DELETE dbo.SeniorityAllowanceRules WHERE Id = @Id;", id);
    }

    // TƯ DUY: Nhận dòng truy vấn hiện tại và trả về một hồ sơ quy định phụ cấp thâm niên.
    private static SeniorityAllowanceRuleDto ReadItem(SqlDataReader reader)
    {
        // Bước 1: Đọc từng cột với kiểu và giá trị mặc định phù hợp.
        return new()
        {
            Id = reader.GetInt32(0),
            Name = reader.GetString(1),
            Description = reader.GetString(2),
            MinimumWorkDays = reader.GetDecimal(3),
            EligibilityConditions = reader.GetString(4),
            AllowanceAmount = reader.GetDecimal(5)
        };
    }

    // TƯ DUY: Nhận lệnh SQL và bản ghi, gán tham số theo các cột cần ghi.
    private static void AddParameters(SqlCommand command, SeniorityAllowanceRuleDto item)
    {
        // Bước 1: Khai báo đúng kiểu dữ liệu và kích thước trước khi chuyển giá trị cho SQL Server.
        command.Parameters.Add("@Id", SqlDbType.Int).Value = item.Id;
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = item.Name;
        command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = item.Description;
        SqlParameterHelper.AddDecimal(command, "@MinimumWorkDays", item.MinimumWorkDays, 5);
        command.Parameters.Add("@EligibilityConditions", SqlDbType.NVarChar, 500).Value = item.EligibilityConditions;
        SqlParameterHelper.AddDecimal(command, "@AllowanceAmount", item.AllowanceAmount, 18);
    }
}
