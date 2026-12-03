using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

// DAO khen thưởng nhân viên: đọc dữ liệu bằng SqlDataReader, ghi bằng SqlCommand như mẫu QLSV.
// MyConnection tạo kết nối; using tự đóng kết nối/bo_doc/lệnh kể cả khi có lỗi.
// @TênThamSố chứa dữ liệu nhập, SQL Server tự sinh mã khi INSERT.
public sealed class EmployeeRewardDAO
{
    private readonly MyConnection connection;
    private readonly SalarySql shared_sql;

    public EmployeeRewardDAO(MyConnection connection)
    {
        this.connection = connection;
        shared_sql = new SalarySql(connection);
    }

    private const string SelectSql = """
        SELECT s.EmployeeReward_ID, s.Employee_ID, s.RewardRule_ID, s.Project_ID,
               s.RewardDate, s.Reason, s.RewardAmount, s.PaymentStatus,
               e.Employee_ID + N' - ' + e.FullName AS EmployeeName, r.Name AS RuleName, COALESCE(p.Name, N'') AS ProjectName
        FROM dbo.EmployeeRewards AS s
        JOIN dbo.Employees AS e ON e.Employee_ID = s.Employee_ID
        JOIN dbo.RewardRules AS r ON r.RewardRule_ID = s.RewardRule_ID
        LEFT JOIN dbo.Projects AS p ON p.Project_ID = s.Project_ID
        ORDER BY s.EmployeeReward_ID DESC;
        """;

    private const string InsertSql = """
        INSERT dbo.EmployeeRewards (Employee_ID, RewardRule_ID, Project_ID, RewardDate,
            Reason, RewardAmount, PaymentStatus)
        OUTPUT INSERTED.EmployeeReward_ID
        VALUES (@EmployeeId, @RewardRuleId, @ProjectId, @RewardDate,
            @Reason, @RewardAmount, @PaymentStatus);
        """;

    private const string UpdateSql = """
        UPDATE dbo.EmployeeRewards
        SET Employee_ID = @EmployeeId, RewardRule_ID = @RewardRuleId, Project_ID = @ProjectId,
            RewardDate = @RewardDate, Reason = @Reason, RewardAmount = @RewardAmount,
            PaymentStatus = @PaymentStatus
        OUTPUT INSERTED.EmployeeReward_ID
        WHERE EmployeeReward_ID = @Id;
        """;

    // Bản đọc đơn giản cho DocDanhSach() của BUS, giống doc_dssv() trong mẫu.
    public List<EmployeeReward> LoadItems()
    {
        List<EmployeeReward> list = new List<EmployeeReward>();
        using SqlConnection connection = this.connection.CreateConnection();
        connection.Open();
        using SqlCommand command = new SqlCommand(SelectSql, connection);
        using SqlDataReader reader = command.ExecuteReader();
        while (reader.Read())
            list.Add(ReadItem(reader));
        return list;
    }

    // Đọc danh sách: mở kết nối, chạy SELECT, duyệt từng dòng rồi trả danh sách về BUS.
    public async Task<List<EmployeeReward>> LoadItemsAsync()
    {
        List<EmployeeReward> list = new List<EmployeeReward>();
        using SqlConnection connection = this.connection.CreateConnection();
        await connection.OpenAsync();
        using SqlCommand command = new SqlCommand(SelectSql, connection);
        using SqlDataReader reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            EmployeeReward reward = ReadItem(reader);
            list.Add(reward);
        }
        return list;
    }

    // Xem mã KT kế tiếp; chỉ đọc sequence, chưa cấp hoặc tiêu thụ mã.
    public Task<string> GetNextIdPreviewAsync()
    {
        return shared_sql.GetNextIdPreviewAsync("dbo.EmployeeRewards_KeySequence", "KT");
    }

    // Lấy ngày áp dụng để BUS kiểm tra ngày thưởng bằng if.
    public DateTime GetRuleEffectiveDate(string id)
    {
        using SqlConnection connection = this.connection.CreateConnection();
        connection.Open();
        using SqlCommand command = new SqlCommand("SELECT EffectiveDate FROM dbo.RewardRules WHERE RewardRule_ID = @Id;", connection);
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = id;
        object? result = command.ExecuteScalar();
        if (result is DateTime date)
            return date;
        throw new InvalidOperationException("Quy định thưởng không còn tồn tại.");
    }

    // HÀM 1 - THÊM: mở kết nối, gán dữ liệu, INSERT và trả mã do SQL Server sinh.
    public string Add(EmployeeReward reward)
    {
        using SqlConnection connection = this.connection.CreateConnection();
        connection.Open();
        using SqlCommand command = new SqlCommand(InsertSql, connection);
        AddParameters(command, reward);
        return ExecuteSaveCommand(command);
    }

    // HÀM 2 - SỬA: dùng UPDATE và mã hiện có; không tìm thấy mã thì báo lỗi.
    public string Edit(EmployeeReward reward)
    {
        using SqlConnection connection = this.connection.CreateConnection();
        connection.Open();
        using SqlCommand command = new SqlCommand(UpdateSql, connection);
        AddParameters(command, reward);
        return ExecuteSaveCommand(command);
    }

    // HÀM 3 - XÓA: gán mã cần xóa vào @Ma rồi thực hiện DELETE.
    public void Delete(string id)
    {
        using SqlConnection connection = this.connection.CreateConnection();
        connection.Open();
        using SqlCommand command = new SqlCommand("DELETE FROM dbo.EmployeeRewards WHERE EmployeeReward_ID = @Id;", connection);
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = id;
        ExecuteDeleteCommand(command);
    }

    // OUTPUT INSERTED trả về mã của bản ghi vừa thêm/sửa; không có mã nghĩa là không cập nhật được.
    private static string ExecuteSaveCommand(SqlCommand command)
    {
        try
        {
            object? result = command.ExecuteScalar();
            if (result is string)
                return (string)result;
            throw new InvalidOperationException("Bản ghi đã thay đổi. Hãy tải lại danh sách.");
        }
        catch (SqlException error)
        {
            throw SqlParameterHelper.CreateWriteException(error);
        }
    }

    // ExecuteNonQuery trả số dòng bị xóa; lỗi 547 là còn dữ liệu liên quan qua khóa ngoại.
    private static void ExecuteDeleteCommand(SqlCommand command)
    {
        try
        {
            int row_count = command.ExecuteNonQuery();
            if (row_count == 0)
                throw new InvalidOperationException("Không tìm thấy bản ghi cần xóa.");
        }
        catch (SqlException error)
        {
            if (error.Number == 547)
                throw new InvalidOperationException("Không thể xóa vì vẫn còn dữ liệu liên quan.", error);
            throw;
        }
    }

    // Gán các cột của một dòng SELECT vào model, đúng thứ tự cột trong CauLenhDoc.
    private static EmployeeReward ReadItem(SqlDataReader reader)
    {
        return new EmployeeReward
        {
            Id = reader.GetString(0),
            EmployeeId = reader.GetString(1),
            RewardRuleId = reader.GetString(2),
            ProjectId = reader.IsDBNull(3) ? null : reader.GetString(3),
            RewardDate = reader.GetDateTime(4),
            Reason = reader.GetString(5),
            RewardAmount = reader.GetDecimal(6),
            PaymentStatus = reader.GetString(7),
            EmployeeName = reader.GetString(8),
            RuleName = reader.GetString(9),
            ProjectName = reader.GetString(10)
        };
    }

    // Khai báo kiểu tham số: NVarChar giữ tiếng Việt, Decimal giữ số tiền và hai chữ số lẻ.
    // DBNull.GiaTri biểu diễn ô NULL của SQL Server, dùng cho dự án/ngày kết thúc không bắt buộc.
    private static void AddParameters(SqlCommand command, EmployeeReward reward)
    {
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = reward.Id;
        command.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = reward.EmployeeId;
        command.Parameters.Add("@RewardRuleId", SqlDbType.VarChar, 25).Value = reward.RewardRuleId;
        command.Parameters.Add("@ProjectId", SqlDbType.VarChar, 25).Value = (object?)reward.ProjectId ?? DBNull.Value;
        command.Parameters.Add("@RewardDate", SqlDbType.Date).Value = reward.RewardDate.Date;
        command.Parameters.Add("@Reason", SqlDbType.NVarChar, 500).Value = reward.Reason;
        SqlParameterHelper.AddDecimal(command, "@RewardAmount", reward.RewardAmount, 18);
        command.Parameters.Add("@PaymentStatus", SqlDbType.NVarChar, 50).Value = reward.PaymentStatus;
    }
}
