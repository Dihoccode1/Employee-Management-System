using System.Collections;
using DAO;
using static BUS.SalaryValidation;

namespace BUS;

// BUS phụ cấp nhân viên: kiểm tra dữ liệu rồi chuyển cho DAO đọc/ghi SQL Server.
// Task<T> biểu diễn kết quả sẽ có sau khi thao tác bất đồng bộ hoàn tất.
// Tên kiểu dữ liệu và thuộc tính như Employee_ID/MaNhanVien dùng chung với DAO nên giữ nguyên.
public sealed class EmployeeAllowanceBUS
{
    private readonly EmployeeAllowanceDAO allowance_dao;
    private readonly SeniorityAllowanceRuleDAO rule_dao;
    private readonly PayrollInputsDAO payroll_inputs_dao;
    // Giống dssv trong mẫu: giữ danh sách đã đọc để tìm kiếm và cập nhật sau khi lưu.
    private ArrayList list = new ArrayList();

    // Hàm khởi tạo nhận ba DAO từ BoTaoDichVu và giữ lại để các hàm bên dưới sử dụng.
    public EmployeeAllowanceBUS(EmployeeAllowanceDAO allowance_dao,
        SeniorityAllowanceRuleDAO rule_dao, PayrollInputsDAO payroll_inputs_dao)
    {
        this.allowance_dao = allowance_dao;
        this.rule_dao = rule_dao;
        this.payroll_inputs_dao = payroll_inputs_dao;
    }

    // Giống DsSV trong mẫu: danh sách đã đọc vào BUS.
    public ArrayList Items
    {
        get { return list; }
    }

    // ĐỌC: gọi DAO rồi nạp ArrayList, giống doc_dssv().
    public void LoadItems()
    {
        list = new ArrayList(allowance_dao.LoadItems());
    }

    // THÊM: kiểm tra, ghi SQL để lấy mã tự sinh rồi thêm đối tượng vào ArrayList.
    public void Add(EmployeeAllowance allowance_item)
    {
        ValidateAndNormalize(allowance_item);
        if (ContainsId(allowance_item.Id))
            throw new ArgumentException("Trùng mã phụ cấp.");
        if (!string.IsNullOrEmpty(allowance_item.Id))
            throw new ArgumentException("Thêm phụ cấp mới phải để trống mã.");
        allowance_item.Id = allowance_dao.Add(allowance_item);
        list.Add(allowance_item);
    }

    // SỬA: nhận vị trí và đối tượng mới, giống sua(vitri, sv) trong mẫu.
    public void Edit(int index, EmployeeAllowance allowance_item)
    {
        ValidateAndNormalize(allowance_item);
        ValidateIndex(index, allowance_item.Id);
        allowance_dao.Edit(allowance_item);
        list.RemoveAt(index);
        list.Insert(index, allowance_item);
    }

    // XÓA: nhận đối tượng, xóa SQL thành công rồi mới bỏ khỏi danh sách.
    public void Delete(EmployeeAllowance allowance_item)
    {
        int index = FindIndex(allowance_item.Id);
        allowance_dao.Delete(allowance_item.Id);
        list.RemoveAt(index);
    }

    // Đọc danh sách phụ cấp nhân viên qua DAO.
    public async Task<List<EmployeeAllowance>> GetAllAsync()
    {
        List<EmployeeAllowance> result = await allowance_dao.LoadItemsAsync();
        list = new ArrayList(result);
        return result;
    }

    // Xem mã PCNV kế tiếp, chưa lưu và chưa tiêu thụ mã.
    public Task<string> GetNextIdPreviewAsync()
    {
        return allowance_dao.GetNextIdPreviewAsync();
    }

    // Lấy các quy định để người dùng chọn khi lập phụ cấp.
    public Task<List<SeniorityAllowanceRule>> GetAllowanceRulesAsync()
    {
        return rule_dao.GetAllAsync();
    }

    // Trả mã/tên dự án để điền danh sách chọn trên màn hình.
    public Task<List<LookupItem>> GetProjectsAsync()
    {
        return payroll_inputs_dao.GetProjectsAsync();
    }

    // Phần nối với Web/WinForms; gọi đúng các hàm đơn giản ở trên trên luồng nền.
    public async Task<string> AddAsync(EmployeeAllowance allowance_item)
    {
        await Task.Run(() => Add(allowance_item));
        return allowance_item.Id;
    }

    public async Task<string> UpdateAsync(EmployeeAllowance allowance_item)
    {
        ArgumentNullException.ThrowIfNull(allowance_item);
        PositiveId(allowance_item.Id, "khoản phụ cấp cần sửa");
        await GetAllAsync();
        int index = FindIndex(allowance_item.Id);
        await Task.Run(() => Edit(index, allowance_item));
        return allowance_item.Id;
    }

    public async Task DeleteAsync(string id)
    {
        PositiveId(id, "khoản phụ cấp");
        await GetAllAsync();
        EmployeeAllowance allowance_item = (EmployeeAllowance)list[FindIndex(id)]!;
        await Task.Run(() => Delete(allowance_item));
    }

    // TÌM KIẾM: trả danh sách phụ cấp có tên nhân viên chứa từ cần tìm.
    public ArrayList Search(string name)
    {
        ArrayList result = new ArrayList();
        name = name.Trim();
        foreach (EmployeeAllowance allowance_item in list)
            if (allowance_item.EmployeeName.Contains(name, StringComparison.OrdinalIgnoreCase))
                result.Add(allowance_item);
        return result;
    }

    // Kiểm tra mã đã có trong danh sách, dùng để phát hiện trùng mã khi thêm.
    public bool ContainsId(string id)
    {
        foreach (EmployeeAllowance allowance_item in list)
        {
            if (allowance_item.Id == id)
                return true;
        }
        return false;
    }

    // Tìm vị trí khi giao diện chỉ truyền mã bản ghi.
    private int FindIndex(string id)
    {
        for (int i = 0; i < list.Count; i++)
        {
            EmployeeAllowance allowance_item = (EmployeeAllowance)list[i]!;
            if (allowance_item.Id == id)
                return i;
        }
        throw new InvalidOperationException("Không tìm thấy khoản phụ cấp cần sửa hoặc xóa.");
    }

    // Sửa đúng dòng đang chọn, không cho đổi mã của bản ghi.
    private void ValidateIndex(int index, string id)
    {
        if (index < 0 || index >= list.Count)
            throw new ArgumentException("Vị trí phụ cấp không hợp lệ.");
        EmployeeAllowance old_record = (EmployeeAllowance)list[index]!;
        if (old_record.Id != id)
            throw new ArgumentException("Không được đổi mã khi sửa phụ cấp.");
    }

    // Dùng chung cho Thêm và Sửa: kiểm tra và làm sạch dữ liệu trước khi ghi SQL.
    private static void ValidateAndNormalize(EmployeeAllowance allowance_item)
    {
        ArgumentNullException.ThrowIfNull(allowance_item);
        PositiveId(allowance_item.EmployeeId, "nhân viên");
        PositiveId(allowance_item.AllowanceRuleId, "quy định phụ cấp");
        // Dấu ?. cho phép ngày kết thúc trống; nếu có ngày thì phải từ ngày bắt đầu trở đi.
        if (allowance_item.EndDate?.Date < allowance_item.StartDate.Date)
            throw new ArgumentException("Ngày kết thúc phải từ ngày bắt đầu trở đi.");
        // KiemTraSo kiểm tra tiền không âm, không vượt giới hạn và có tối đa hai số thập phân.
        Number(allowance_item.AllowanceAmount, "Số tiền phụ cấp", MaximumMoney);
        // Chuẩn hóa nội dung trên đối tượng, giống cách gán thuộc tính trong mẫu.
        allowance_item.Reason = CleanText(allowance_item.Reason, "Lý do", 500);
        allowance_item.PaymentStatus = CleanText(allowance_item.PaymentStatus, "Trạng thái chi trả", 50, true);
    }
}
