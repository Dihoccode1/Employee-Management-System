using System.Data;
using DAO.Infrastructure;
using DTO.SalaryInformation.RewardRules;
using Microsoft.Data.SqlClient;

namespace DAO.SalaryInformation.RewardRules;

// Xử lý dữ liệu quy định thưởng cho SalaryInformationService.cs, dùng SalarySql.cs để chạy truy vấn.
public sealed class RewardRuleDao
{
    private readonly SalarySql _sql;

    // TƯ DUY: Nhận đối tượng tạo kết nối và khởi tạo DAO cho nhóm lương.
    public RewardRuleDao(MyConnection connection_factory)
    {
        // Bước 1: Tạo đối tượng chạy lệnh SQL từ cấu hình được truyền vào.
        _sql = new SalarySql(connection_factory);
    }

    // TƯ DUY: Trả về danh sách quy định thưởng đã lưu.
    public Task<List<RewardRuleDto>> GetAllAsync()
    {
        // Bước 1: Đọc dữ liệu từ nguồn hiện tại rồi chuyển cho nơi gọi.
        return _sql.ReadAsync(
            """
            SELECT s.Id, s.Name, s.Description, s.MinimumWorkDays,
                   s.RewardConditions, s.RewardAmount, s.EffectiveDate
            FROM dbo.RewardRules AS s
            ORDER BY s.Id DESC;
            """, ReadItem);
    }

    // TƯ DUY: Nhận dữ liệu quy định thưởng, trả về kết quả lưu hoặc báo lỗi.
    public Task<int> SaveAsync(RewardRuleDto item)
    {
        // Bước 1: Kiểm tra dữ liệu hoặc chuẩn bị tham số trước khi ghi.
        return _sql.SaveAsync(
            item.Id == 0
                ? """
                INSERT dbo.RewardRules (Name, Description, MinimumWorkDays, RewardConditions,
                    RewardAmount, EffectiveDate)
                OUTPUT INSERTED.Id
                VALUES (@Name, @Description, @MinimumWorkDays, @RewardConditions,
                    @RewardAmount, @EffectiveDate);
                """
                : """
                UPDATE dbo.RewardRules
                SET Name = @Name, Description = @Description, MinimumWorkDays = @MinimumWorkDays,
                    RewardConditions = @RewardConditions, RewardAmount = @RewardAmount, EffectiveDate = @EffectiveDate
                OUTPUT INSERTED.Id
                WHERE Id = @Id;
                """,
            command => AddParameters(command, item));
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa quy định thưởng.
    public Task DeleteAsync(int id)
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        return _sql.DeleteAsync("DELETE dbo.RewardRules WHERE Id = @Id;", id);
    }

    // TƯ DUY: Nhận dòng truy vấn hiện tại và trả về một hồ sơ quy định thưởng.
    private static RewardRuleDto ReadItem(SqlDataReader reader)
    {
        // Bước 1: Đọc từng cột với kiểu và giá trị mặc định phù hợp.
        return new()
        {
            Id = reader.GetInt32(0),
            Name = reader.GetString(1),
            Description = reader.GetString(2),
            MinimumWorkDays = reader.GetDecimal(3),
            RewardConditions = reader.GetString(4),
            RewardAmount = reader.GetDecimal(5),
            EffectiveDate = reader.GetDateTime(6)
        };
    }

    // TƯ DUY: Nhận lệnh SQL và bản ghi, gán tham số theo các cột cần ghi.
    private static void AddParameters(SqlCommand command, RewardRuleDto item)
    {
        // Bước 1: Khai báo đúng kiểu dữ liệu và kích thước trước khi chuyển giá trị cho SQL Server.
        command.Parameters.Add("@Id", SqlDbType.Int).Value = item.Id;
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = item.Name;
        command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = item.Description;
        SqlParameterHelper.AddDecimal(command, "@MinimumWorkDays", item.MinimumWorkDays, 5);
        command.Parameters.Add("@RewardConditions", SqlDbType.NVarChar, 500).Value = item.RewardConditions;
        SqlParameterHelper.AddDecimal(command, "@RewardAmount", item.RewardAmount, 18);
        command.Parameters.Add("@EffectiveDate", SqlDbType.Date).Value = item.EffectiveDate.Date;
    }
}
