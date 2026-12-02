using DAO;
using static BUS.SalaryValidation;

namespace BUS;

// BUS phụ cấp nhân viên: kiểm tra dữ liệu rồi chuyển cho DAO đọc/ghi SQL Server.
// Task<T> biểu diễn kết quả sẽ có sau khi thao tác bất đồng bộ hoàn tất.
// Tên kiểu dữ liệu và thuộc tính như Employee_ID/EmployeeId dùng chung với DAO nên giữ nguyên.
public sealed class EmployeeSeniorityAllowanceService
{
    private readonly EmployeeSeniorityAllowanceDao _dao_phu_cap;
    private readonly SeniorityAllowanceRuleDao _dao_quy_dinh;
    private readonly PayrollInputsDao _dao_du_lieu_luong;

    // Hàm khởi tạo nhận ba DAO từ ServiceFactory và giữ lại để các hàm bên dưới sử dụng.
    public EmployeeSeniorityAllowanceService(EmployeeSeniorityAllowanceDao dao_phu_cap,
        SeniorityAllowanceRuleDao dao_quy_dinh, PayrollInputsDao dao_du_lieu_luong)
    {
        _dao_phu_cap = dao_phu_cap;
        _dao_quy_dinh = dao_quy_dinh;
        _dao_du_lieu_luong = dao_du_lieu_luong;
    }

    // HÀM 1 (GetAllAsync): không nhận đầu vào; trả danh sách phụ cấp nhân viên qua DAO.
    public Task<List<EmployeeSeniorityAllowance>> LayDanhSachAsync()
    {
        return _dao_phu_cap.GetAllAsync();
    }

    // HÀM 2 (GetNextIdPreviewAsync): xem mã PCNV kế tiếp, chưa lưu và chưa tiêu thụ mã.
    public Task<string> XemMaTiepTheoAsync()
    {
        return _dao_phu_cap.GetNextIdPreviewAsync();
    }

    // HÀM 3 (GetAllowanceRulesAsync): lấy các quy định để người dùng chọn khi lập phụ cấp.
    public Task<List<SeniorityAllowanceRule>> LayQuyDinhPhuCapAsync()
    {
        return _dao_quy_dinh.GetAllAsync();
    }

    // HÀM 4 (GetProjectsAsync): trả mã/tên dự án để điền danh sách chọn trên form.
    public Task<List<Lookup>> LayDanhSachDuAnAsync()
    {
        return _dao_du_lieu_luong.GetProjectsAsync();
    }

    // Hàm nghiệp vụ bổ sung: nhận khoản phụ cấp, kiểm tra rồi trả về mã bản ghi đã lưu.
    public Task<string> LuuAsync(EmployeeSeniorityAllowance phu_cap)
    {
        // Mã bản ghi được để trống khi thêm mới; mã nhân viên và quy định phải được chọn.
        RecordId(phu_cap.Id);
        PositiveId(phu_cap.EmployeeId, "nhân viên");
        PositiveId(phu_cap.AllowanceRuleId, "quy định phụ cấp");
        // Dấu ?. cho phép ngày kết thúc trống; nếu có ngày thì phải từ ngày bắt đầu trở đi.
        if (phu_cap.EndDate?.Date < phu_cap.StartDate.Date)
            throw new ArgumentException("Ngày kết thúc phải từ ngày bắt đầu trở đi.");
        // Number kiểm tra tiền không âm, không vượt giới hạn và có tối đa hai số thập phân.
        Number(phu_cap.AllowanceAmount, "Số tiền phụ cấp", MaximumMoney);
        // with tạo bản sao với nội dung đã làm sạch; DAO tự phân biệt thêm mới và cập nhật.
        return _dao_phu_cap.SaveAsync(phu_cap with
        {
            Reason = CleanText(phu_cap.Reason, "Lý do", 500),
            PaymentStatus = CleanText(phu_cap.PaymentStatus, "Trạng thái chi trả", 50, true)
        });
    }

    // HÀM 5 (DeleteAsync): nhận mã phụ cấp, kiểm tra không trống rồi yêu cầu DAO xóa.
    public Task XoaAsync(string ma_phu_cap)
    {
        return _dao_phu_cap.DeleteAsync(PositiveId(ma_phu_cap, "khoản phụ cấp"));
    }
}
