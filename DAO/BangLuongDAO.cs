using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

// DAO bảng lương: đọc dữ liệu bằng SqlDataReader, ghi bằng SqlCommand như mẫu QLSV.
// MyConnection tạo kết nối; using tự đóng kết nối/reader/lệnh kể cả khi có lỗi.
// @TênThamSố chứa dữ liệu nhập, SQL Server tự sinh mã khi INSERT.
public sealed class BangLuongDAO
{
    private readonly MyConnection _ket_noi;
    private readonly SalarySql _du_lieu_chung;

    public BangLuongDAO(MyConnection ket_noi)
    {
        _ket_noi = ket_noi;
        _du_lieu_chung = new SalarySql(ket_noi);
    }

    private const string CauLenhDoc = """
        SELECT s.Payroll_ID, s.Employee_ID, s.EmployeeAllowance_ID, s.MonthlyAttendance_ID,
               s.SalaryMonth, s.SalaryYear, s.SalaryQuarter, s.WorkDays,
               s.HolidayBonus, s.ProjectBonus, s.PositionAllowance, s.SeniorityAllowance,
               s.ProjectAllowance, s.Penalty, s.BaseSalary, s.NetSalary,
               s.Status, e.Employee_ID + N' - ' + e.FullName AS EmployeeName
        FROM dbo.Payroll AS s
        JOIN dbo.Employees AS e ON e.Employee_ID = s.Employee_ID
        ORDER BY s.Payroll_ID DESC;
        """;

    private const string CauLenhThem = """
        INSERT dbo.Payroll (Employee_ID, EmployeeAllowance_ID, MonthlyAttendance_ID, SalaryMonth,
            SalaryYear, SalaryQuarter, WorkDays, HolidayBonus,
            ProjectBonus, PositionAllowance, SeniorityAllowance, ProjectAllowance,
            Penalty, BaseSalary, NetSalary, Status)
        OUTPUT INSERTED.Payroll_ID
        VALUES (@EmployeeId, @AllowanceId, @MonthlyAttendanceId, @SalaryMonth,
            @SalaryYear, @SalaryQuarter, @WorkDays, @HolidayBonus,
            @ProjectBonus, @PositionAllowance, @SeniorityAllowance, @ProjectAllowance,
            @Penalty, @BaseSalary, @NetSalary, @Status);
        """;

    private const string CauLenhSua = """
        UPDATE dbo.Payroll
        SET Employee_ID = @EmployeeId, EmployeeAllowance_ID = @AllowanceId, MonthlyAttendance_ID = @MonthlyAttendanceId,
            SalaryMonth = @SalaryMonth, SalaryYear = @SalaryYear, SalaryQuarter = @SalaryQuarter,
            WorkDays = @WorkDays, HolidayBonus = @HolidayBonus, ProjectBonus = @ProjectBonus,
            PositionAllowance = @PositionAllowance, SeniorityAllowance = @SeniorityAllowance, ProjectAllowance = @ProjectAllowance,
            Penalty = @Penalty, BaseSalary = @BaseSalary, NetSalary = @NetSalary,
            Status = @Status
        OUTPUT INSERTED.Payroll_ID
        WHERE Payroll_ID = @Id;
        """;

    // Đọc danh sách: mở kết nối, chạy SELECT, duyệt từng dòng rồi trả danh sách về BUS.
    public async Task<List<Payroll>> DocDanhSachAsync()
    {
        List<Payroll> danh_sach = new List<Payroll>();
        using SqlConnection ket_noi = _ket_noi.CreateConnection();
        await ket_noi.OpenAsync();
        using SqlCommand lenh = new SqlCommand(CauLenhDoc, ket_noi);
        using SqlDataReader bo_doc = await lenh.ExecuteReaderAsync();
        while (await bo_doc.ReadAsync())
        {
            Payroll bang_luong = DocMotDong(bo_doc);
            danh_sach.Add(bang_luong);
        }
        return danh_sach;
    }

    // Xem mã BL kế tiếp; chỉ đọc sequence, chưa cấp hoặc tiêu thụ mã.
    public Task<string> XemMaTiepTheoAsync()
    {
        return _du_lieu_chung.GetNextIdPreviewAsync("dbo.Payroll_KeySequence", "BL");
    }

    // HÀM 1 - THÊM: mở kết nối, gán dữ liệu, INSERT và trả mã do SQL Server sinh.
    public async Task<string> ThemAsync(Payroll bang_luong)
    {
        using SqlConnection ket_noi = _ket_noi.CreateConnection();
        await ket_noi.OpenAsync();
        using SqlCommand lenh = new SqlCommand(CauLenhThem, ket_noi);
        GanThamSo(lenh, bang_luong);
        return await ThucHienLenhLuuAsync(lenh);
    }

    // HÀM 2 - SỬA: dùng UPDATE và mã hiện có; không tìm thấy mã thì báo lỗi.
    public async Task<string> SuaAsync(Payroll bang_luong)
    {
        using SqlConnection ket_noi = _ket_noi.CreateConnection();
        await ket_noi.OpenAsync();
        using SqlCommand lenh = new SqlCommand(CauLenhSua, ket_noi);
        GanThamSo(lenh, bang_luong);
        return await ThucHienLenhLuuAsync(lenh);
    }

    // HÀM 3 - XÓA: gán mã cần xóa vào @Ma rồi thực hiện DELETE.
    public async Task XoaAsync(string ma)
    {
        using SqlConnection ket_noi = _ket_noi.CreateConnection();
        await ket_noi.OpenAsync();
        using SqlCommand lenh = new SqlCommand("DELETE FROM dbo.Payroll WHERE Payroll_ID = @Ma;", ket_noi);
        lenh.Parameters.Add("@Ma", SqlDbType.VarChar, 25).Value = ma;
        await ThucHienLenhXoaAsync(lenh);
    }

    // OUTPUT INSERTED trả về mã của bản ghi vừa thêm/sửa; không có mã nghĩa là không cập nhật được.
    private static async Task<string> ThucHienLenhLuuAsync(SqlCommand lenh)
    {
        try
        {
            object? ket_qua = await lenh.ExecuteScalarAsync();
            if (ket_qua is string)
                return (string)ket_qua;
            throw new InvalidOperationException("Bản ghi đã thay đổi. Hãy tải lại danh sách.");
        }
        catch (SqlException loi)
        {
            throw SqlParameterHelper.CreateWriteException(loi);
        }
    }

    // ExecuteNonQuery trả số dòng bị xóa; lỗi 547 là còn dữ liệu liên quan qua khóa ngoại.
    private static async Task ThucHienLenhXoaAsync(SqlCommand lenh)
    {
        try
        {
            int so_dong = await lenh.ExecuteNonQueryAsync();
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

    // Gán các cột của một dòng SELECT vào model, đúng thứ tự cột trong CauLenhDoc.
    private static Payroll DocMotDong(SqlDataReader bo_doc)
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
            EmployeeName = bo_doc.GetString(17)
        };
    }

    // Khai báo kiểu tham số: NVarChar giữ tiếng Việt, Decimal giữ số tiền và hai chữ số lẻ.
    // DBNull.Value biểu diễn ô NULL của SQL Server, dùng cho dự án/ngày kết thúc không bắt buộc.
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
    }
}
