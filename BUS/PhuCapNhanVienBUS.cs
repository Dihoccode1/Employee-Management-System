using System.Collections;
using DAO;
using static BUS.SalaryValidation;

namespace BUS;

// BUS phụ cấp nhân viên: kiểm tra dữ liệu rồi chuyển cho DAO đọc/ghi SQL Server.
// Task<T> biểu diễn kết quả sẽ có sau khi thao tác bất đồng bộ hoàn tất.
// Tên kiểu dữ liệu và thuộc tính như Employee_ID/EmployeeId dùng chung với DAO nên giữ nguyên.
public sealed class PhuCapNhanVienBUS
{
    private readonly PhuCapNhanVienDAO _dao_phu_cap;
    private readonly SeniorityAllowanceRuleDao _dao_quy_dinh;
    private readonly PayrollInputsDao _dao_du_lieu_luong;
    // Giống dssv trong mẫu: giữ danh sách đã đọc để tìm kiếm và cập nhật sau khi lưu.
    private ArrayList _danh_sach = new ArrayList();

    // Hàm khởi tạo nhận ba DAO từ ServiceFactory và giữ lại để các hàm bên dưới sử dụng.
    public PhuCapNhanVienBUS(PhuCapNhanVienDAO dao_phu_cap,
        SeniorityAllowanceRuleDao dao_quy_dinh, PayrollInputsDao dao_du_lieu_luong)
    {
        _dao_phu_cap = dao_phu_cap;
        _dao_quy_dinh = dao_quy_dinh;
        _dao_du_lieu_luong = dao_du_lieu_luong;
    }

    // Đọc danh sách phụ cấp nhân viên qua DAO.
    public async Task<List<EmployeeSeniorityAllowance>> LayDanhSachAsync()
    {
        List<EmployeeSeniorityAllowance> ket_qua = await _dao_phu_cap.DocDanhSachAsync();
        _danh_sach = new ArrayList(ket_qua);
        return ket_qua;
    }

    // Xem mã PCNV kế tiếp, chưa lưu và chưa tiêu thụ mã.
    public Task<string> XemMaTiepTheoAsync()
    {
        return _dao_phu_cap.XemMaTiepTheoAsync();
    }

    // Lấy các quy định để người dùng chọn khi lập phụ cấp.
    public Task<List<SeniorityAllowanceRule>> LayQuyDinhPhuCapAsync()
    {
        return _dao_quy_dinh.GetAllAsync();
    }

    // Trả mã/tên dự án để điền danh sách chọn trên form.
    public Task<List<Lookup>> LayDanhSachDuAnAsync()
    {
        return _dao_du_lieu_luong.GetProjectsAsync();
    }

    // HÀM 1 - THÊM: chỉ nhận bản ghi chưa có mã; trả mã PCNV do SQL Server tạo.
    public async Task<string> ThemAsync(EmployeeSeniorityAllowance phu_cap)
    {
        ArgumentNullException.ThrowIfNull(phu_cap); // Không nhận đối tượng rỗng.
        if (phu_cap.Id != string.Empty)
            throw new ArgumentException("Thêm phụ cấp mới phải để trống mã.");
        EmployeeSeniorityAllowance phu_cap_hop_le = KiemTraVaChuanHoa(phu_cap);
        string ma = await _dao_phu_cap.ThemAsync(phu_cap_hop_le);
        _danh_sach.Add(phu_cap_hop_le with { Id = ma }); // SQL cấp mã rồi mới thêm vào ArrayList.
        return ma;
    }

    // HÀM 2 - SỬA: yêu cầu mã hiện có; trả mã bản ghi vừa cập nhật.
    public async Task<string> SuaAsync(EmployeeSeniorityAllowance phu_cap)
    {
        ArgumentNullException.ThrowIfNull(phu_cap);
        PositiveId(phu_cap.Id, "khoản phụ cấp cần sửa"); // Mã rỗng sẽ báo lỗi, không thêm nhầm.
        EmployeeSeniorityAllowance phu_cap_hop_le = KiemTraVaChuanHoa(phu_cap);
        string ma = await _dao_phu_cap.SuaAsync(phu_cap_hop_le);
        CapNhatDanhSach(phu_cap_hop_le); // Chỉ đổi ArrayList sau khi SQL đã lưu thành công.
        return ma;
    }

    // HÀM 3 - XÓA: nhận mã, kiểm tra rồi gọi DAO; không tìm thấy hoặc có ràng buộc sẽ báo lỗi.
    public async Task XoaAsync(string ma_phu_cap)
    {
        if (string.IsNullOrWhiteSpace(ma_phu_cap))
            throw new ArgumentException("Hãy chọn khoản phụ cấp.");
        await _dao_phu_cap.XoaAsync(ma_phu_cap);
        XoaKhoiDanhSach(ma_phu_cap);
    }

    // HÀM 4 - TÌM KIẾM: giống timkiem(ma) trong mẫu, tìm trên ArrayList đã nạp.
    public bool TimKiem(string ma)
    {
        foreach (EmployeeSeniorityAllowance phu_cap in _danh_sach)
        {
            if (phu_cap.Id == ma)
                return true;
        }
        return false;
    }

    // Tìm vị trí bản ghi cũ rồi thay bằng bản mới, giữ nguyên thứ tự danh sách.
    private void CapNhatDanhSach(EmployeeSeniorityAllowance phu_cap_moi)
    {
        for (int i = 0; i < _danh_sach.Count; i++)
        {
            EmployeeSeniorityAllowance phu_cap_cu = (EmployeeSeniorityAllowance)_danh_sach[i]!;
            if (phu_cap_cu.Id == phu_cap_moi.Id)
            {
                _danh_sach[i] = phu_cap_moi;
                return;
            }
        }
        _danh_sach.Add(phu_cap_moi); // Form chưa tải danh sách thì bổ sung bản vừa sửa.
    }

    // Duyệt ngược để xóa theo mã; gọi sau khi DAO xóa thành công.
    private void XoaKhoiDanhSach(string ma)
    {
        for (int i = _danh_sach.Count - 1; i >= 0; i--)
        {
            EmployeeSeniorityAllowance phu_cap = (EmployeeSeniorityAllowance)_danh_sach[i]!;
            if (phu_cap.Id == ma)
                _danh_sach.RemoveAt(i);
        }
    }

    // Dùng chung cho Thêm và Sửa: trả bản sao hợp lệ, chưa ghi database.
    private static EmployeeSeniorityAllowance KiemTraVaChuanHoa(EmployeeSeniorityAllowance phu_cap)
    {
        PositiveId(phu_cap.EmployeeId, "nhân viên");
        PositiveId(phu_cap.AllowanceRuleId, "quy định phụ cấp");
        // Dấu ?. cho phép ngày kết thúc trống; nếu có ngày thì phải từ ngày bắt đầu trở đi.
        if (phu_cap.EndDate?.Date < phu_cap.StartDate.Date)
            throw new ArgumentException("Ngày kết thúc phải từ ngày bắt đầu trở đi.");
        // Number kiểm tra tiền không âm, không vượt giới hạn và có tối đa hai số thập phân.
        Number(phu_cap.AllowanceAmount, "Số tiền phụ cấp", MaximumMoney);
        // with tạo bản sao với nội dung đã làm sạch; không thay đổi đối tượng đầu vào.
        return phu_cap with
        {
            Reason = CleanText(phu_cap.Reason, "Lý do", 500),
            PaymentStatus = CleanText(phu_cap.PaymentStatus, "Trạng thái chi trả", 50, true)
        };
    }
}
