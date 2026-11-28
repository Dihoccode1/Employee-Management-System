using BUS.SalaryInformation;
using DTO.SalaryInformation.RewardRules;

namespace GUI.Forms.SalaryInformation.RewardRules;

// Hiển thị và nhận thao tác quy định thưởng qua SalaryInformationService.cs.
internal sealed class RewardRuleForm : SalaryFormBase<RewardRuleDto>
{
    private readonly SalaryInformationService _service;
    private readonly TextBox _name = TextBoxFor(100);
    private readonly TextBox _description = TextBoxFor(500);
    private readonly NumericUpDown _minimum_days = NumberBox(999.99m);
    private readonly TextBox _conditions = TextBoxFor(500);
    private readonly NumericUpDown _amount = NumberBox(MaximumMoney);
    private readonly DateTimePicker _effective_date = DateBox();

    // TƯ DUY: Nhận service hoặc cấu hình cần thiết để mở màn hình quy định thưởng.
    public RewardRuleForm(SalaryInformationService service)
        : base("Quy định thưởng", "Mức thưởng", item => $"{item.Name} {item.Description} {item.RewardConditions}", item => item.RewardAmount)
    {
        // Bước 1: Chuẩn bị vùng nhập và vùng hiển thị quy định thưởng trước khi nhận thao tác.
        _service = service;
        AddField("Tên quy định", _name);
        AddField("Mô tả", _description);
        AddField("Ngày công tối thiểu", _minimum_days);
        AddField("Điều kiện", _conditions);
        AddField("Mức thưởng", _amount);
        AddField("Ngày áp dụng", _effective_date);

        AddColumn(nameof(RewardRuleDto.Id), "Mã");
        AddColumn(nameof(RewardRuleDto.Name), "Tên");
        AddColumn(nameof(RewardRuleDto.MinimumWorkDays), "Ngày công tối thiểu", "N2");
        AddColumn(nameof(RewardRuleDto.RewardAmount), "Mức thưởng", "N2");
        AddColumn(nameof(RewardRuleDto.EffectiveDate), "Ngày áp dụng", "dd/MM/yyyy");
        AddColumn(nameof(RewardRuleDto.RewardConditions), "Điều kiện");
        AddColumn(nameof(RewardRuleDto.Description), "Mô tả");
    }

    // TƯ DUY: Tải lại dữ liệu nguồn để cập nhật màn hình quy định thưởng.
    protected override async Task LoadRecordsAsync()
    {
        // Bước 1: Lấy dữ liệu theo yêu cầu hiện tại trước khi hiển thị và khôi phục lựa chọn.
        SetRecords(await _service.GetRewardRulesAsync());
    }

    // TƯ DUY: Chuyển dữ liệu của dòng đã chọn vào vùng nhập hoặc danh sách liên quan.
    protected override void FillInputs()
    {
        // Bước 1: Kiểm tra lựa chọn hợp lệ trước khi đưa thông tin lên form.
        if (Grid.CurrentRow?.DataBoundItem is not RewardRuleDto item)
            return;

        SelectedId = item.Id;
        _name.Text = item.Name;
        _description.Text = item.Description;
        _minimum_days.Value = item.MinimumWorkDays;
        _conditions.Text = item.RewardConditions;
        _amount.Value = item.RewardAmount;
        SetDate(_effective_date, item.EffectiveDate);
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
        SetDate(_effective_date, DateTime.Today);
    }

    // TƯ DUY: Nhận dữ liệu hiện tại và trả về kết quả lưu bản ghi.
    protected override Task<int> SaveRecordAsync()
    {
        // Bước 1: Chuẩn bị các trường cần lưu, dùng mã bản ghi để phân biệt thêm và sửa.
        return _service.SaveRewardRuleAsync(new RewardRuleDto
        {
            Id = SelectedId,
            Name = _name.Text,
            Description = _description.Text,
            MinimumWorkDays = _minimum_days.Value,
            RewardConditions = _conditions.Text,
            EffectiveDate = _effective_date.Value.Date,
            RewardAmount = _amount.Value
        });
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa quy định thưởng.
    protected override Task DeleteRecordAsync()
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        return _service.DeleteRewardRuleAsync(SelectedId);
    }
}
