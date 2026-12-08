using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

// DAO phụ cấp nhân viên: đọc dữ liệu bằng SqlDataReader, ghi bằng SqlCommand như mẫu QLSV.
// MyConnection tạo kết nối; using tự đóng kết nối/bo_doc/lệnh kể cả khi có lỗi.
// @TênThamSố chứa dữ liệu nhập, SQL Server tự sinh mã khi INSERT.
public sealed class PhuCapNhanVienDAO
{
    private readonly MyConnection ket_noi;
    private readonly SalarySql sql_dung_chung;

    public PhuCapNhanVienDAO(MyConnection ket_noi)
    {
        this.ket_noi = ket_noi;
        sql_dung_chung = new SalarySql(ket_noi);
    }

    private const string CauLenhDoc = """
        SELECT s.EmployeeAllowance_ID, s.Employee_ID, s.AllowanceRule_ID, s.Project_ID,
               s.AllowanceAmount, s.StartDate, s.EndDate, s.Reason,
               s.PaymentStatus, e.Employee_ID + N' - ' + e.FullName AS EmployeeName, r.Name AS RuleName, COALESCE(p.Name, N'') AS ProjectName
        FROM dbo.PhuCapNhanVien AS s
        JOIN dbo.NhanVien AS e ON e.Employee_ID = s.Employee_ID
        JOIN dbo.QuyDinhPhuCap AS r ON r.AllowanceRule_ID = s.AllowanceRule_ID
        LEFT JOIN dbo.DuAn AS p ON p.Project_ID = s.Project_ID
        ORDER BY s.EmployeeAllowance_ID DESC;
        """;

    private const string CauLenhThem = """
        INSERT dbo.PhuCapNhanVien (Employee_ID, AllowanceRule_ID, Project_ID, AllowanceAmount,
            StartDate, EndDate, Reason, PaymentStatus)
        OUTPUT INSERTED.EmployeeAllowance_ID
        VALUES (@EmployeeId, @AllowanceRuleId, @ProjectId, @AllowanceAmount,
            @StartDate, @EndDate, @Reason, @PaymentStatus);
        """;

    private const string CauLenhSua = """
        UPDATE dbo.PhuCapNhanVien
        SET Employee_ID = @EmployeeId, AllowanceRule_ID = @AllowanceRuleId, Project_ID = @ProjectId,
            AllowanceAmount = @AllowanceAmount, StartDate = @StartDate, EndDate = @EndDate,
            Reason = @Reason, PaymentStatus = @PaymentStatus
        OUTPUT INSERTED.EmployeeAllowance_ID
        WHERE EmployeeAllowance_ID = @Id;
        """;

    // Bản đọc đơn giản cho DocDanhSach() của BUS, giống doc_dssv() trong mẫu.
    public List<EmployeeAllowance> DocDanhSach()
    {
        List<EmployeeAllowance> danh_sach = new List<EmployeeAllowance>();
        using SqlConnection ket_noi = this.ket_noi.CreateConnection();
        ket_noi.Open();
        using SqlCommand lenh = new SqlCommand(CauLenhDoc, ket_noi);
        using SqlDataReader bo_doc = lenh.ExecuteReader();
        while (bo_doc.Read())
            danh_sach.Add(DocBanGhi(bo_doc));
        return danh_sach;
    }

    // Đọc danh sách: mở kết nối, chạy SELECT, duyệt từng dòng rồi trả danh sách về BUS.
    public async Task<List<EmployeeAllowance>> DocDanhSachAsync()
    {
        List<EmployeeAllowance> danh_sach = new List<EmployeeAllowance>();
        using SqlConnection ket_noi = this.ket_noi.CreateConnection();
        await ket_noi.OpenAsync();
        using SqlCommand lenh = new SqlCommand(CauLenhDoc, ket_noi);
        using SqlDataReader bo_doc = await lenh.ExecuteReaderAsync();
        while (await bo_doc.ReadAsync())
        {
            EmployeeAllowance phu_cap = DocBanGhi(bo_doc);
            danh_sach.Add(phu_cap);
        }
        return danh_sach;
    }

    // Xem mã PCNV kế tiếp; chỉ đọc sequence, chưa cấp hoặc tiêu thụ mã.
    public Task<string> XemMaKeTiepAsync()
    {
        return sql_dung_chung.GetNextIdPreviewAsync("dbo.EmployeeSeniorityAllowances_KeySequence", "PCNV");
    }

    // HÀM 1 - THÊM: mở kết nối, gán dữ liệu, INSERT và trả mã do SQL Server sinh.
    public string Them(EmployeeAllowance phu_cap)
    {
        using SqlConnection ket_noi = this.ket_noi.CreateConnection();
        ket_noi.Open();
        using SqlCommand lenh = new SqlCommand(CauLenhThem, ket_noi);
        GanThamSo(lenh, phu_cap);
        return ThucHienLenhLuu(lenh);
    }

    internal async Task<string> InsertInTransactionAsync(EmployeeAllowance item, SqlConnection connection, SqlTransaction transaction)
    {
        using var command = new SqlCommand(CauLenhThem, connection, transaction);
        GanThamSo(command, item);
        return await command.ExecuteScalarAsync() as string
            ?? throw new InvalidOperationException("Không lưu được phụ cấp.");
    }

    // HÀM 2 - SỬA: dùng UPDATE và mã hiện có; không tìm thấy mã thì báo lỗi.
    public string Sua(EmployeeAllowance phu_cap)
    {
        using SqlConnection ket_noi = this.ket_noi.CreateConnection();
        ket_noi.Open();
        using SqlCommand lenh = new SqlCommand(CauLenhSua, ket_noi);
        GanThamSo(lenh, phu_cap);
        return ThucHienLenhLuu(lenh);
    }

    // HÀM 3 - XÓA: gán mã cần xóa vào @Ma rồi thực hiện DELETE.
    public void Xoa(string ma)
    {
        using SqlConnection ket_noi = this.ket_noi.CreateConnection();
        ket_noi.Open();
        using SqlCommand lenh = new SqlCommand("DELETE FROM dbo.PhuCapNhanVien WHERE EmployeeAllowance_ID = @Id;", ket_noi);
        lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = ma;
        ThucHienLenhXoa(lenh);
    }

    // OUTPUT INSERTED trả về mã của bản ghi vừa thêm/sửa; không có mã nghĩa là không cập nhật được.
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

    // ExecuteNonQuery trả số dòng bị xóa; lỗi 547 là còn dữ liệu liên quan qua khóa ngoại.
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

    // Gán các cột của một dòng SELECT vào model, đúng thứ tự cột trong CauLenhDoc.
    private static EmployeeAllowance DocBanGhi(SqlDataReader bo_doc)
    {
        return new EmployeeAllowance
        {
            Id = bo_doc.GetString(0),
            EmployeeId = bo_doc.GetString(1),
            AllowanceRuleId = bo_doc.GetString(2),
            ProjectId = bo_doc.IsDBNull(3) ? null : bo_doc.GetString(3),
            AllowanceAmount = bo_doc.GetDecimal(4),
            StartDate = bo_doc.GetDateTime(5),
            EndDate = bo_doc.IsDBNull(6) ? null : bo_doc.GetDateTime(6),
            Reason = bo_doc.GetString(7),
            PaymentStatus = bo_doc.GetString(8),
            EmployeeName = bo_doc.GetString(9),
            RuleName = bo_doc.GetString(10),
            ProjectName = bo_doc.GetString(11)
        };
    }

    // Khai báo kiểu tham số: NVarChar giữ tiếng Việt, Decimal giữ số tiền và hai chữ số lẻ.
    // DBNull.GiaTri biểu diễn ô NULL của SQL Server, dùng cho dự án/ngày kết thúc không bắt buộc.
    private static void GanThamSo(SqlCommand lenh, EmployeeAllowance phu_cap)
    {
        lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = phu_cap.Id;
        lenh.Parameters.Add("@EmployeeId", SqlDbType.VarChar, 25).Value = phu_cap.EmployeeId;
        lenh.Parameters.Add("@AllowanceRuleId", SqlDbType.VarChar, 25).Value = phu_cap.AllowanceRuleId;
        lenh.Parameters.Add("@ProjectId", SqlDbType.VarChar, 25).Value = (object?)phu_cap.ProjectId ?? DBNull.Value;
        SqlParameterHelper.AddDecimal(lenh, "@AllowanceAmount", phu_cap.AllowanceAmount, 18);
        lenh.Parameters.Add("@StartDate", SqlDbType.Date).Value = phu_cap.StartDate.Date;
        lenh.Parameters.Add("@EndDate", SqlDbType.Date).Value = (object?)phu_cap.EndDate?.Date ?? DBNull.Value;
        lenh.Parameters.Add("@Reason", SqlDbType.NVarChar, 500).Value = phu_cap.Reason;
        lenh.Parameters.Add("@PaymentStatus", SqlDbType.NVarChar, 50).Value = phu_cap.PaymentStatus;
    }
}
