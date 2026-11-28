using BUS.SalaryInformation;
using DTO.SalaryInformation.SeniorityAllowanceRules;

namespace GUI.Forms.SalaryInformation.SeniorityAllowanceRules;

// Hiển thị và nhận thao tác quy định phụ cấp thâm niên qua SalaryInformationService.cs.
internal sealed class SeniorityAllowanceRuleForm : SalaryFormBase<SeniorityAllowanceRuleDto>
{
    private readonly SalaryInformationService _service;
    private readonly TextBox _name = TextBoxFor(100);
    private readonly TextBox _description = TextBoxFor(500);
    private readonly NumericUpDown _minimum_days = NumberBox(999.99m);
    private readonly TextBox _conditions = TextBoxFor(500);
    private readonly NumericUpDown _amount = NumberBox(MaximumMoney);

    // TƯ DUY: Nhận service hoặc cấu hình cần thiết để mở màn hình quy định phụ cấp thâm niên.
    public SeniorityAllowanceRuleForm(SalaryInformationService service)
        : base("Quy định phụ cấp thâm niên", "Mức phụ cấp", item => $"{item.Name} {item.Description} {item.EligibilityConditions}", item => item.AllowanceAmount)
    {
        // Bước 1: Chuẩn bị vùng nhập và vùng hiển thị quy định phụ cấp thâm niên trước khi nhận thao tác.
        _service = service;
        AddField("Tên quy định", _name);
        AddField("Mô tả", _description);
        AddField("Ngày công tối thiểu", _minimum_days);
        AddField("Điều kiện", _conditions);
        AddField("Mức phụ cấp", _amount);

        AddColumn(nameof(SeniorityAllowanceRuleDto.Id), "Mã");
        AddColumn(nameof(SeniorityAllowanceRuleDto.Name), "Tên");
        AddColumn(nameof(SeniorityAllowanceRuleDto.MinimumWorkDays), "Ngày công tối thiểu", "N2");
        AddColumn(nameof(SeniorityAllowanceRuleDto.AllowanceAmount), "Mức phụ cấp", "N2");
        AddColumn(nameof(SeniorityAllowanceRuleDto.EligibilityConditions), "Điều kiện");
        AddColumn(nameof(SeniorityAllowanceRuleDto.Description), "Mô tả");
    }

    // TƯ DUY: Tải lại dữ liệu nguồn để cập nhật màn hình quy định phụ cấp thâm niên.
    protected override async Task LoadRecordsAsync()
    {
        // Bước 1: Lấy dữ liệu theo yêu cầu hiện tại trước khi hiển thị và khôi phục lựa chọn.
        SetRecords(await _service.GetAllowanceRulesAsync());
    }

    // TƯ DUY: Chuyển dữ liệu của dòng đã chọn vào vùng nhập hoặc danh sách liên quan.
    protected override void FillInputs()
    {
        // Bước 1: Kiểm tra lựa chọn hợp lệ trước khi đưa thông tin lên form.
        if (Grid.CurrentRow?.DataBoundItem is not SeniorityAllowanceRuleDto item)
            return;

        SelectedId = item.Id;
        _name.Text = item.Name;
        _description.Text = item.Description;
        _minimum_days.Value = item.MinimumWorkDays;
        _conditions.Text = item.EligibilityConditions;
        _amount.Value = item.AllowanceAmount;
    }

    // TƯ DUY: Đặt lại vùng nhập để chuẩn bị cho một bản ghi mới.
    protected override void ClearInputs()
    {
        // Bước 1: Xóa lựa chọn cũ và phục hồi các giá trị mặc định.
        _name.Clear();
        _description.Clear();
        _minimum_days.Value = 0;
        _conditions.Clear();
        _amount.Value = 0;
    }

    // TƯ DUY: Nhận dữ liệu hiện tại và trả về kết quả lưu bản ghi.
    protected override Task<int> SaveRecordAsync()
    {
        // Bước 1: Chuẩn bị các trường cần lưu, dùng mã bản ghi để phân biệt thêm và sửa.
        return _service.SaveAllowanceRuleAsync(new SeniorityAllowanceRuleDto
        {
            Id = SelectedId,
            Name = _name.Text,
            Description = _description.Text,
            MinimumWorkDays = _minimum_days.Value,
            EligibilityConditions = _conditions.Text,
            AllowanceAmount = _amount.Value
        });
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa quy định phụ cấp thâm niên.
    protected override Task DeleteRecordAsync()
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        return _service.DeleteAllowanceRuleAsync(SelectedId);
    }
}
