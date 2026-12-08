using DAO;

namespace GUI;

internal sealed partial class PayrollForm
{
    private readonly ComboBox _entry_project=ChoiceBox(), _entry_allowance_rule=ChoiceBox(), _entry_reward_rule=ChoiceBox();
    private readonly TextBox _entry_allowance_amount=OutputBox(), _entry_reward_amount=OutputBox();
    private PayrollEntryOptions _entry_options=new();

    private void InitializeProjectEntry()
    {
        _entry_project.Name="PayrollProjectSelection";
        _entry_allowance_rule.Name="PayrollProjectAllowanceRule"; _entry_reward_rule.Name="PayrollProjectRewardRule";
        _entry_allowance_amount.Name="PayrollProjectAllowanceAmount";
        _entry_reward_amount.Name="PayrollProjectRewardAmount";
        _entry_project.SelectedValueChanged+=(_,_)=>ScheduleAutoFill();
        _entry_allowance_rule.SelectedValueChanged+=(_,_)=> {
            _entry_allowance_amount.Text=SelectedProjectAllowance().ToString("N2");
            ScheduleAutoFill();
        };
        _entry_reward_rule.SelectedValueChanged+=(_,_)=> {
            _entry_reward_amount.Text=SelectedProjectReward().ToString("N2");
            ScheduleAutoFill();
        };
    }

    // Số tiền lấy từ quy định đã chọn, không lấy từ nội dung ô chỉ đọc.
    private decimal SelectedProjectAllowance() => _entry_options.AllowanceRules
        .FirstOrDefault(rule=>rule.IsProjectAllowance && rule.Id==ChoiceId(_entry_allowance_rule))?.AllowanceAmount??0;

    private decimal SelectedProjectReward() => _entry_options.RewardRules
        .FirstOrDefault(rule=>rule.RewardKind=="PROJECT" && rule.Id==ChoiceId(_entry_reward_rule))?.RewardAmount??0;

    private async Task LoadProjectEntryOptionsAsync()
    {
        _entry_options=await _service.PayrollEntry.GetOptionsAsync();
        BindChoices(_entry_project,[new() { Id="",Name="Không thêm khoản dự án" },
            .._entry_options.Projects.Select(project=>new LookupItem { Id=project.Id,Name=$"{project.Id} - {project.Name}" })]);
        BindChoices(_entry_allowance_rule,[new() { Id="",Name="Không tạo phụ cấp mới" },
            .._entry_options.AllowanceRules.Where(rule=>rule.IsProjectAllowance).Select(rule=>new LookupItem {Id=rule.Id,Name=$"{rule.Id} - {rule.Name}"})]);
        BindChoices(_entry_reward_rule,[new() { Id="",Name="Không tạo thưởng mới" },
            .._entry_options.RewardRules.Where(rule=>rule.RewardKind=="PROJECT").Select(rule=>new LookupItem {Id=rule.Id,Name=$"{rule.Id} - {rule.Name}"})]);
    }

    private void ClearProjectEntry()
    {
        foreach(var box in new[] {_entry_project,_entry_allowance_rule,_entry_reward_rule})
            if (box.Items.Count>0) box.SelectedIndex=0;
        _entry_allowance_amount.Text=_entry_reward_amount.Text=0m.ToString("N2");
    }

    private PayrollProjectSelection ReadProjectEntry()
    {
        var selection=new PayrollProjectSelection { ProjectId=ChoiceId(_entry_project),AllowanceRuleId=ChoiceId(_entry_allowance_rule),
            RewardRuleId=ChoiceId(_entry_reward_rule),AllowanceAmount=SelectedProjectAllowance(),RewardAmount=SelectedProjectReward() };
        if (_selected_id.Length>0 && (selection.ProjectId.Length>0 || selection.AllowanceRuleId.Length>0 || selection.RewardRuleId.Length>0))
            throw new ArgumentException("Chỉ tạo khoản dự án mới khi Thêm bảng lương; sửa khoản đã có tại Phụ cấp/Khen thưởng nhân viên.");
        return selection;
    }
}
