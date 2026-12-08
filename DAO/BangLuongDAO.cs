using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class BangLuongDAO
{
    // 4. TÌM KIẾM: kiểm tra bảng lương đã tồn tại theo mã nhân viên, tháng và năm; trả true/false.
    public async Task<bool> PeriodExistsAsync(string employee_id,int month,int year)
    {
        using var connection=ket_noi.CreateConnection(); await connection.OpenAsync();
        using var command=connection.CreateCommand();
        command.CommandText="SELECT COUNT(*) FROM dbo.BangLuong WITH(UPDLOCK,HOLDLOCK) WHERE Employee_ID=@Employee AND SalaryMonth=@Month AND SalaryYear=@Year;";
        command.Parameters.Add("@Employee",SqlDbType.VarChar,25).Value=employee_id;
        command.Parameters.Add("@Month",SqlDbType.Int).Value=month; command.Parameters.Add("@Year",SqlDbType.Int).Value=year;
        return Convert.ToInt32(await command.ExecuteScalarAsync())>0;
    }
    private readonly MyConnection ket_noi;
    private readonly SalarySql sql_dung_chung;

    public BangLuongDAO(MyConnection ket_noi)
    {
        this.ket_noi = ket_noi;
        sql_dung_chung = new SalarySql(ket_noi);
    }

    private const string CauLenhDocCoBan = """
        SELECT s.Payroll_ID, s.Employee_ID, s.EmployeeAllowance_ID, s.MonthlyAttendance_ID,
               s.SalaryMonth, s.SalaryYear, s.SalaryQuarter, s.WorkDays,
               s.HolidayBonus, s.ProjectBonus, s.PositionAllowance, s.SeniorityAllowance,
               s.ProjectAllowance, s.Penalty, s.BaseSalary, s.NetSalary,
               s.Status, e.Employee_ID + N' - ' + e.FullName AS EmployeeName,
               COALESCE(s.PenaltyReason,N''), COALESCE(s.PositionAllowanceReason,N''), s.SourceDetailsJson,
               s.PenaltyRule_ID, r.Name, r.Description, r.PenaltyAmount, r.EffectiveDate
        FROM dbo.BangLuong AS s
        JOIN dbo.NhanVien AS e ON e.Employee_ID = s.Employee_ID
        LEFT JOIN dbo.QuyDinhPhat AS r ON r.PenaltyRule_ID = s.PenaltyRule_ID
        """;
    private const string CauLenhDoc=CauLenhDocCoBan+"\nORDER BY s.Payroll_ID DESC OPTION(LOOP JOIN,MAXDOP 1);";

    private const string CauLenhThem = """
        INSERT dbo.BangLuong (Employee_ID, EmployeeAllowance_ID, MonthlyAttendance_ID, SalaryMonth,
            SalaryYear, SalaryQuarter, WorkDays, HolidayBonus,
            ProjectBonus, PositionAllowance, SeniorityAllowance, ProjectAllowance,
            Penalty, BaseSalary, NetSalary, Status, PenaltyReason, PositionAllowanceReason, SourceDetailsJson, PenaltyRule_ID)
        OUTPUT INSERTED.Payroll_ID
        VALUES (@EmployeeId, @AllowanceId, @MonthlyAttendanceId, @SalaryMonth,
            @SalaryYear, @SalaryQuarter, @WorkDays, @HolidayBonus,
            @ProjectBonus, @PositionAllowance, @SeniorityAllowance, @ProjectAllowance,
            @Penalty, @BaseSalary, @NetSalary, @Status, @PenaltyReason, @PositionAllowanceReason, @SourceDetailsJson, @PenaltyRuleId);
        """;

    private const string CauLenhSua = """
        UPDATE dbo.BangLuong
        SET Employee_ID = @EmployeeId, EmployeeAllowance_ID = @AllowanceId, MonthlyAttendance_ID = @MonthlyAttendanceId,
            SalaryMonth = @SalaryMonth, SalaryYear = @SalaryYear, SalaryQuarter = @SalaryQuarter,
            WorkDays = @WorkDays, HolidayBonus = @HolidayBonus, ProjectBonus = @ProjectBonus,
            PositionAllowance = @PositionAllowance, SeniorityAllowance = @SeniorityAllowance, ProjectAllowance = @ProjectAllowance,
            Penalty = @Penalty, BaseSalary = @BaseSalary, NetSalary = @NetSalary,
            Status = @Status, PenaltyReason=@PenaltyReason, PositionAllowanceReason=@PositionAllowanceReason,
            SourceDetailsJson=@SourceDetailsJson, PenaltyRule_ID=@PenaltyRuleId
        OUTPUT INSERTED.Payroll_ID
        WHERE Payroll_ID = @Id;
        """;

    public List<Payroll> DocDanhSach()
    {
        List<Payroll> danh_sach = new List<Payroll>();
        using SqlConnection ket_noi = this.ket_noi.CreateConnection();
        ket_noi.Open();
        using SqlCommand lenh = new SqlCommand(CauLenhDoc, ket_noi);
        using SqlDataReader bo_doc = lenh.ExecuteReader();
        while (bo_doc.Read())
            danh_sach.Add(DocBanGhi(bo_doc));
        return danh_sach;
    }

    public async Task<List<Payroll>> DocDanhSachAsync()
    {
        List<Payroll> danh_sach = new List<Payroll>();
        using SqlConnection ket_noi = this.ket_noi.CreateConnection();
        await ket_noi.OpenAsync();
        using SqlCommand lenh = new SqlCommand(CauLenhDoc, ket_noi);
        using SqlDataReader bo_doc = await lenh.ExecuteReaderAsync();
        while (await bo_doc.ReadAsync())
        {
            Payroll bang_luong = DocBanGhi(bo_doc);
            danh_sach.Add(bang_luong);
        }
        return danh_sach;
    }

    public Task<string> XemMaKeTiepAsync()
    {
        return sql_dung_chung.GetNextIdPreviewAsync("dbo.Payroll_KeySequence", "BL");
    }

    public Task<List<Payroll>> DocTheoKyAsync(int thang,int nam) => sql_dung_chung.ReadAsync(
        CauLenhDocCoBan+"\nWHERE s.SalaryMonth=@Month AND s.SalaryYear=@Year ORDER BY s.Payroll_ID DESC OPTION(LOOP JOIN,MAXDOP 1);",
        DocBanGhi,lenh=>
        {
            lenh.Parameters.Add("@Month",SqlDbType.Int).Value=thang;
            lenh.Parameters.Add("@Year",SqlDbType.Int).Value=nam;
        });

    // 1. THÊM BẢNG LƯƠNG VÀO DATABASE.
    public string Them(Payroll bang_luong)
    {
        using SqlConnection ket_noi = this.ket_noi.CreateConnection();
        ket_noi.Open();
        using SqlCommand lenh = new SqlCommand(CauLenhThem, ket_noi);
        GanThamSo(lenh, bang_luong);
        return ThucHienLenhLuu(lenh);
    }

    internal async Task<string> InsertInTransactionAsync(Payroll item, SqlConnection connection, SqlTransaction transaction)
    {
        using var command = new SqlCommand(CauLenhThem, connection, transaction);
        GanThamSo(command, item);
        return await command.ExecuteScalarAsync() as string
            ?? throw new InvalidOperationException("Không lưu được bảng lương.");
    }

    // 2. SỬA BẢNG LƯƠNG TRONG DATABASE.
    public async Task UpdateManyAsync(IReadOnlyList<(Payroll Original,Payroll Updated)> changes,
        MonthlyAttendance? originalAttendance=null,MonthlyAttendance? editedAttendance=null)
    {
        using var connection=ket_noi.CreateConnection();
        await connection.OpenAsync();
        using var transaction=connection.BeginTransaction(System.Data.IsolationLevel.Serializable);
        try
        {
            if(originalAttendance is not null && editedAttendance is not null)
                await MonthlyAttendanceDAO.UpdateInTransactionAsync(originalAttendance,editedAttendance,connection,transaction);
            foreach(var (original,item) in changes)
            {
                using var command=new SqlCommand(CauLenhSua.Replace("WHERE Payroll_ID = @Id;",
                    "WHERE Payroll_ID = @Id AND NetSalary=@OldNet AND PositionAllowance=@OldPosition AND Penalty=@OldPenalty AND Status=@OldStatus;"),connection,transaction);
                GanThamSo(command,item);
                command.Parameters.AddWithValue("@OldNet",original.NetSalary);
                command.Parameters.AddWithValue("@OldPosition",original.PositionAllowance);
                command.Parameters.AddWithValue("@OldPenalty",original.Penalty);
                command.Parameters.AddWithValue("@OldStatus",original.Status);
                if(await command.ExecuteScalarAsync() is not string)
                    throw new InvalidOperationException($"Bảng lương {original.Id} đã thay đổi. Hãy mở lại bảng trước khi lưu.");
            }
            await transaction.CommitAsync();
        }
        catch {await transaction.RollbackAsync();throw;}
    }

    public string Sua(Payroll bang_luong)
    {
        using SqlConnection ket_noi = this.ket_noi.CreateConnection();
        ket_noi.Open();
        using SqlCommand lenh = new SqlCommand(CauLenhSua, ket_noi);
        GanThamSo(lenh, bang_luong);
        return ThucHienLenhLuu(lenh);
    }

    // 3. XÓA BẢNG LƯƠNG KHỎI DATABASE.
    public void Xoa(string ma)
    {
        using SqlConnection ket_noi = this.ket_noi.CreateConnection();
        ket_noi.Open();
        using SqlCommand lenh = new SqlCommand("DELETE FROM dbo.BangLuong WHERE Payroll_ID = @Id;", ket_noi);
        lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = ma;
        ThucHienLenhXoa(lenh);
    }

    private static string ThucHienLenhLuu(SqlCommand lenh)
    {
        try
        {
            object? ket_qua = lenh.ExecuteScalar();
            if (ket_qua is string)
                return (string)ket_qua;
            throw new InvalidOperationException("Bản ghi đã thay đổi. Hãy tải lại danh sách.");
        }
        catch (SqlException loi)
        {
            throw SqlParameterHelper.CreateWriteException(loi);
        }
    }

    private static void ThucHienLenhXoa(SqlCommand lenh)
    {
        try
        {
            int so_dong = lenh.ExecuteNonQuery();
            if (so_dong == 0)
                throw new InvalidOperationException("Không tìm thấy bản ghi cần xóa.");
        }
        catch (SqlException loi)
        {
            if (loi.Number == 547)
                throw new InvalidOperationException("Không thể xóa vì vẫn còn dữ liệu liên quan.", loi);
            throw;
        }
    }

    private static Payroll DocBanGhi(SqlDataReader bo_doc)
    {
        return new Payroll
        {
            Id = bo_doc.GetString(0),
            EmployeeId = bo_doc.GetString(1),
            AllowanceId = bo_doc.IsDBNull(2) ? null : bo_doc.GetString(2),
            MonthlyAttendanceId = bo_doc.GetString(3),
            SalaryMonth = bo_doc.GetInt32(4),
            SalaryYear = bo_doc.GetInt32(5),
            SalaryQuarter = bo_doc.GetInt32(6),
            WorkDays = bo_doc.GetDecimal(7),
            HolidayBonus = bo_doc.GetDecimal(8),
            ProjectBonus = bo_doc.GetDecimal(9),
            PositionAllowance = bo_doc.GetDecimal(10),
            SeniorityAllowance = bo_doc.GetDecimal(11),
            ProjectAllowance = bo_doc.GetDecimal(12),
            Penalty = bo_doc.GetDecimal(13),
            BaseSalary = bo_doc.GetDecimal(14),
            NetSalary = bo_doc.GetDecimal(15),
            Status = bo_doc.GetString(16),
            EmployeeName = bo_doc.GetString(17), PenaltyReason = bo_doc.GetString(18),
            PositionAllowanceReason = bo_doc.GetString(19),
            SourceDetails = bo_doc.IsDBNull(20) ? null : PayrollSourceSerializer.Deserialize(bo_doc.GetString(20)),
            PenaltyRuleId = bo_doc.IsDBNull(21) ? null : bo_doc.GetString(21),
            PenaltyRule = bo_doc.IsDBNull(21) ? null : new PenaltyRule
            {
                Id = bo_doc.GetString(21), Name = bo_doc.GetString(22), Description = bo_doc.GetString(23),
                PenaltyAmount = bo_doc.GetDecimal(24), EffectiveDate = bo_doc.GetDateTime(25)
            }
        };
    }

    private static void GanThamSo(SqlCommand lenh, Payroll bang_luong)
    {
        lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = bang_luong.Id;
        lenh.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = bang_luong.EmployeeId;
        lenh.Parameters.Add("@AllowanceId", SqlDbType.VarChar, 25).Value = (object?)bang_luong.AllowanceId ?? DBNull.Value;
        lenh.Parameters.Add("@MonthlyAttendanceId", SqlDbType.VarChar, 25).Value = bang_luong.MonthlyAttendanceId;
        lenh.Parameters.Add("@SalaryMonth", SqlDbType.Int).Value = bang_luong.SalaryMonth;
        lenh.Parameters.Add("@SalaryYear", SqlDbType.Int).Value = bang_luong.SalaryYear;
        lenh.Parameters.Add("@SalaryQuarter", SqlDbType.Int).Value = bang_luong.SalaryQuarter;
        SqlParameterHelper.AddDecimal(lenh, "@WorkDays", bang_luong.WorkDays, 5);
        SqlParameterHelper.AddDecimal(lenh, "@HolidayBonus", bang_luong.HolidayBonus, 18);
        SqlParameterHelper.AddDecimal(lenh, "@ProjectBonus", bang_luong.ProjectBonus, 18);
        SqlParameterHelper.AddDecimal(lenh, "@PositionAllowance", bang_luong.PositionAllowance, 18);
        SqlParameterHelper.AddDecimal(lenh, "@SeniorityAllowance", bang_luong.SeniorityAllowance, 18);
        SqlParameterHelper.AddDecimal(lenh, "@ProjectAllowance", bang_luong.ProjectAllowance, 18);
        SqlParameterHelper.AddDecimal(lenh, "@Penalty", bang_luong.Penalty, 18);
        SqlParameterHelper.AddDecimal(lenh, "@BaseSalary", bang_luong.BaseSalary, 18);
        SqlParameterHelper.AddDecimal(lenh, "@NetSalary", bang_luong.NetSalary, 18);
        lenh.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = bang_luong.Status;
        lenh.Parameters.Add("@PenaltyReason", SqlDbType.NVarChar, 500).Value = bang_luong.PenaltyReason;
        lenh.Parameters.Add("@PenaltyRuleId", SqlDbType.VarChar, 25).Value = (object?)bang_luong.PenaltyRuleId ?? DBNull.Value;
        lenh.Parameters.Add("@PositionAllowanceReason", SqlDbType.NVarChar, 500).Value = bang_luong.PositionAllowanceReason;
        lenh.Parameters.Add("@SourceDetailsJson", SqlDbType.NVarChar, -1).Value = bang_luong.SourceDetails is null
            ? DBNull.Value : PayrollSourceSerializer.Serialize(bang_luong.SourceDetails);
    }
}
