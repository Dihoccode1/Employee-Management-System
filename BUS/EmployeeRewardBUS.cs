using System.Collections;
using DAO;
using static BUS.SalaryValidation;

namespace BUS;

// BUS khen thưởng nhân viên: kiểm tra thông tin thưởng rồi gọi DAO đọc/ghi dữ liệu.
// Async là hàm bất đồng bộ; await chờ kết quả mà không chặn luồng giao diện.
public sealed class EmployeeRewardBUS
{
    private readonly EmployeeRewardDAO reward_dao;
    private readonly RewardRuleDAO rule_dao;
    private readonly PayrollInputsDAO payroll_inputs_dao;
    // Danh sách trong bộ nhớ, tương tự dssv của mẫu quản lý sinh viên.
    private ArrayList list = new ArrayList();

    // Nhận DAO từ BoTaoDichVu; BUS dùng DAO để truy cập dữ liệu, không viết SQL tại đây.
    public EmployeeRewardBUS(EmployeeRewardDAO reward_dao,
        RewardRuleDAO rule_dao, PayrollInputsDAO payroll_inputs_dao)
    {
        this.reward_dao = reward_dao;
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
        list = new ArrayList(reward_dao.LoadItems());
    }

    // THÊM: kiểm tra, ghi SQL để lấy mã tự sinh rồi thêm đối tượng vào ArrayList.
    public void Add(EmployeeReward reward)
    {
        ArgumentNullException.ThrowIfNull(reward);
        CreationPeriodValidation.Day(reward.RewardDate,"Ngày thưởng");
        ValidateAndNormalize(reward);
        if (ContainsId(reward.Id))
            throw new ArgumentException("Trùng mã khen thưởng.");
        if (!string.IsNullOrEmpty(reward.Id))
            throw new ArgumentException("Thêm khen thưởng mới phải để trống mã.");
        reward.Id = reward_dao.Add(reward);
        list.Add(reward);
    }

    // SỬA: nhận vị trí và đối tượng mới, giống sua(vitri, sv) trong mẫu.
    public void Edit(int index, EmployeeReward reward)
    {
        ValidateAndNormalize(reward);
        ValidateIndex(index, reward.Id);
        reward_dao.Edit(reward);
        list.RemoveAt(index);
        list.Insert(index, reward);
    }

    // XÓA: nhận đối tượng, xóa SQL thành công rồi mới bỏ khỏi danh sách.
    public void Delete(EmployeeReward reward)
    {
        int index = FindIndex(reward.Id);
        reward_dao.Delete(reward.Id);
        list.RemoveAt(index);
    }

    // Đọc danh sách các khoản thưởng nhân viên.
    public async Task<List<EmployeeReward>> GetAllAsync()
    {
        List<EmployeeReward> result = await reward_dao.LoadItemsAsync();
        list = new ArrayList(result);
        return result;
    }

    // Xem trước mã KT kế tiếp; SQL Server cấp mã khi lưu.
    public Task<string> GetNextIdPreviewAsync()
    {
        return reward_dao.GetNextIdPreviewAsync();
    }

    // Lấy danh sách quy định để điền vào ô chọn quy định thưởng.
    public Task<List<RewardRule>> GetRewardRulesAsync()
    {
        return rule_dao.GetAllAsync();
    }

    // Lấy mã/tên dự án, dùng khi lập khoản thưởng gắn với dự án.
    public Task<List<LookupItem>> GetProjectsAsync()
    {
        return payroll_inputs_dao.GetProjectsAsync();
    }

    // Phần nối với Web/WinForms; gọi đúng các hàm đơn giản ở trên trên luồng nền.
    public async Task<string> AddAsync(EmployeeReward reward)
    {
        await Task.Run(() => Add(reward));
        return reward.Id;
    }

    public async Task<string> UpdateAsync(EmployeeReward reward)
    {
        ArgumentNullException.ThrowIfNull(reward);
        PositiveId(reward.Id, "khoản khen thưởng cần sửa");
        await GetAllAsync();
        int index = FindIndex(reward.Id);
        await Task.Run(() => Edit(index, reward));
        return reward.Id;
    }

    public async Task DeleteAsync(string id)
    {
        PositiveId(id, "khoản khen thưởng");
        await GetAllAsync();
        EmployeeReward reward = (EmployeeReward)list[FindIndex(id)]!;
        await Task.Run(() => Delete(reward));
    }

    // TÌM KIẾM: trả danh sách khen thưởng có tên nhân viên chứa từ cần tìm.
    public ArrayList Search(string name)
    {
        ArrayList result = new ArrayList();
        name = name.Trim();
        foreach (EmployeeReward reward in list)
            if (reward.EmployeeName.Contains(name, StringComparison.OrdinalIgnoreCase))
                result.Add(reward);
        return result;
    }

    // Kiểm tra mã đã có trong danh sách, dùng để phát hiện trùng mã khi thêm.
    public bool ContainsId(string id)
    {
        foreach (EmployeeReward reward in list)
        {
            if (reward.Id == id)
                return true;
        }
        return false;
    }

    // Tìm vị trí khi giao diện chỉ truyền mã bản ghi.
    private int FindIndex(string id)
    {
        for (int i = 0; i < list.Count; i++)
        {
            EmployeeReward reward = (EmployeeReward)list[i]!;
            if (reward.Id == id)
                return i;
        }
        throw new InvalidOperationException("Không tìm thấy khoản khen thưởng cần sửa hoặc xóa.");
    }

    // Sửa đúng dòng đang chọn, không cho đổi mã của bản ghi.
    private void ValidateIndex(int index, string id)
    {
        if (index < 0 || index >= list.Count)
            throw new ArgumentException("Vị trí khen thưởng không hợp lệ.");
        EmployeeReward old_record = (EmployeeReward)list[index]!;
        if (old_record.Id != id)
            throw new ArgumentException("Không được đổi mã khi sửa khen thưởng.");
    }

    // Dùng chung cho Thêm và Sửa: kiểm tra số tiền, quy định, ngày thưởng và chuỗi nhập.
    private void ValidateAndNormalize(EmployeeReward reward)
    {
        ArgumentNullException.ThrowIfNull(reward);
        PositiveId(reward.EmployeeId, "nhân viên");
        PositiveId(reward.RewardRuleId, "quy định thưởng");
        Number(reward.RewardAmount, "Số tiền thưởng", MaximumMoney);
        DateTime effective_date = reward_dao.GetRuleEffectiveDate(reward.RewardRuleId);
        // Không cho thưởng trước ngày quy định bắt đầu có hiệu lực.
        if (reward.RewardDate.Date < effective_date.Date)
            throw new ArgumentException("Ngày thưởng phải từ ngày áp dụng quy định trở đi.");

        // Làm sạch chuỗi trước khi lưu ở hàm Thêm/Sửa; ở đây chưa ghi cơ sở dữ liệu.
        reward.Reason = CleanText(reward.Reason, "Lý do", 500);
        reward.PaymentStatus = CleanText(reward.PaymentStatus, "Trạng thái chi trả", 50, true);
    }
}
