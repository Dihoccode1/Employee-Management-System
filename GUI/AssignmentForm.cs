using System.Collections;
using BUS;
using DAO;

namespace GUI;

public sealed class AssignmentForm : ActionManagementFormBase
{
    private readonly AssignmentBUS _service;
    private readonly ProjectTaskBUS _tasks;
    private readonly ProjectLookupBUS _lookups;
    private readonly EmployeeBUS? _employee_service;
    private ArrayList _items = new();
    private AssignmentSearchFilter? _applied_filter;
    private readonly TextBox _filter_project_code = new() { Name = "FilterProjectId", PlaceholderText = "VD: DA001", MaxLength = 25 };
    private readonly TextBox _filter_detail_code = new() { Name = "FilterProjectDetailId", PlaceholderText = "VD: CTDA001", MaxLength = 25 };
    private readonly TextBox _filter_code = new() {PlaceholderText="VD: PC001"};
    private readonly ComboBox _filter_status = SearchLayoutHelper.CreateList();
    private readonly TextBox _filter_task = new() { Name = "FilterTaskId", PlaceholderText = "VD: CVIEC001", MaxLength = 25 };
    private readonly ComboBox _filter_employee = ChoiceBox();
    private readonly TextBox _filter_progress_from = new() { PlaceholderText = "Không giới hạn (0–100)" };
    private readonly TextBox _filter_progress_to = new() { PlaceholderText = "Không giới hạn (0–100)" };
    private readonly TextBox _filter_score_from = new() { PlaceholderText = "Không giới hạn (0–100)" };
    private readonly TextBox _filter_score_to = new() { PlaceholderText = "Không giới hạn (0–100)" };
    private readonly DateTimePicker _filter_assigned_from = DateBox(true), _filter_assigned_to = DateBox(true);

    private readonly ComboBox _task_id_box = ChoiceBox();
    private readonly ComboBox _employee_id_box = ChoiceBox();
    private readonly DateTimePicker _assigned_date_box = DateBox(false);
    private readonly DateTimePicker _start_date_box = DateBox(false);
    private readonly DateTimePicker _deadline_box = DateBox(false);
    private readonly DateTimePicker _completed_date_box = DateBox(true);
    private readonly NumericUpDown _completion_percentage_box = NumberBox(100);
    private readonly NumericUpDown _contribution_score_box = NumberBox(100);
    private readonly TextBox _status_box = new() { MaxLength = 50 };
    private readonly TextBox _notes_box = new() { MaxLength = 2000 };

    public AssignmentForm(
        AssignmentBUS service,
        ProjectTaskBUS tasks,
        ProjectLookupBUS lookups,
        EmployeeBUS? employee_service = null)
        : base("Quản lý phân công", "phân công")
    {
        _service = service;
        _tasks = tasks;
        _lookups = lookups;
        _employee_service = employee_service;
        _search_box.PlaceholderText = "Tìm mã dự án (DA001), mã phân công, công việc hoặc nhân viên...";

        AddField("Công việc", _task_id_box);
        if (_employee_service is not null)
            AddFieldWithLookup("Nhân viên", _employee_id_box, async (_, _) => await RunAsync(LookupEmployeeAsync));
        else
            AddField("Nhân viên", _employee_id_box);
        AddField("Ngày phân công", _assigned_date_box);
        AddField("Ngày bắt đầu", _start_date_box);
        AddField("Hạn hoàn thành", _deadline_box);
        AddField("Ngày hoàn thành", _completed_date_box);
        AddField("Tiến độ (%)", _completion_percentage_box);
        AddField("Điểm đóng góp (0-100)", _contribution_score_box);
        AddField("Trạng thái", _status_box);
        AddField("Ghi chú", _notes_box);

        AddColumn(nameof(Assignment.Id), "Mã", null);
        AddColumn(nameof(Assignment.TaskName), "Công việc", null);
        AddColumn(nameof(Assignment.EmployeeId), "Mã NV", null);
        AddColumn(nameof(Assignment.EmployeeName), "Nhân viên", null);
        AddColumn(nameof(Assignment.ProjectName), "Dự án", null);
        AddColumn(nameof(Assignment.CompletionPercentage), "Tiến độ (%)", "N2");
        AddColumn(nameof(Assignment.ContributionScore), "Điểm đóng góp", "N2");
        AddColumn(nameof(Assignment.Status), "Trạng thái", null);
        AddColumn(nameof(Assignment.AssignedDate), "Ngày phân công", "dd/MM/yyyy");
        AddColumn(nameof(Assignment.StartDate), "Ngày bắt đầu", "dd/MM/yyyy");
        AddColumn(nameof(Assignment.Deadline), "Hạn hoàn thành", "dd/MM/yyyy");
        AddColumn(nameof(Assignment.CompletedDate), "Ngày hoàn thành", "dd/MM/yyyy");
        AddColumn(nameof(Assignment.Notes), "Ghi chú", null);
        _advanced_search.AddField("Mã phân công:", _filter_code);
        _advanced_search.AddField("Trạng thái:", _filter_status);
        _advanced_search.AddField("Mã dự án:", _filter_project_code);
        _advanced_search.AddField("Mã chi tiết dự án:", _filter_detail_code);
        _advanced_search.AddField("Mã công việc:", _filter_task);
        _advanced_search.AddField("Nhân viên:", _filter_employee);
        _advanced_search.AddField("Tiến độ từ/đến (%):", AdvancedSearchPanel.AddField(_filter_progress_from,_filter_progress_to));
        _advanced_search.AddField("Điểm từ/đến:", AdvancedSearchPanel.AddField(_filter_score_from,_filter_score_to));
        _advanced_search.AddField("Phân công từ/đến:", AdvancedSearchPanel.AddField(_filter_assigned_from,_filter_assigned_to));
        _filter_assigned_from.Checked = _filter_assigned_to.Checked = false;
        AddRecordDetails<Assignment>(item =>
        {
            using var dialog = ProjectRecordDetailsDialog.ForAssignment(item);
            dialog.ShowDialog(this);
            return Task.CompletedTask;
        });
    }

    private async Task LookupEmployeeAsync()
    {
        if (_employee_service is null)
            return;

        try
        {
            List<Employee> employees = await _employee_service.GetAllAsync();
            using var dialog = new EmployeeLookupForm(_employee_service, employees);
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            Employee? selected = EmployeeLookupForm.TakeSelection();
            if (selected is not null)
                _employee_id_box.SelectedValue = selected.Id;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Lỗi tra cứu nhân viên", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    protected override Task<string> GetNextIdPreviewAsync() => _service.GetNextIdPreviewAsync();

    protected override async Task LoadRecordsAsync()
    {
        var tasks = await _tasks.GetAllAsync();
        var choices = tasks.Select(item => new LookupItem
        {
            Id = item.Id,
            Name = $"#{item.Id} - {item.Name} ({item.ProjectName})"
        }).ToList();
        BindChoices(_task_id_box, choices);
        var employees = await _lookups.GetEmployeesAsync();
        BindChoices(_employee_id_box, employees);
        BindSearchChoices(_filter_employee, employees);
        _items = new ArrayList(await _service.GetAllAsync());
        SearchLayoutHelper.Load(_filter_status,_items.Cast<Assignment>().Select(m=>m.Status));
    }

    protected override void ApplySearch()
    {
        var source = _applied_filter is null ? _items : new ArrayList(_service.SearchFiltered(_items, _applied_filter));
        _grid.DataSource = _service.Search(source, _search_box.Text);
    }

    protected override void SetAdvancedFilter()
    {
        var filter = new AssignmentSearchFilter
        {
            Id = _filter_code.Text,
            ProjectId = _filter_project_code.Text,
            ProjectDetailId = _filter_detail_code.Text,
            TaskId = _filter_task.Text,
            EmployeeId = ChoiceId(_filter_employee),
            Status = SearchLayoutHelper.Value(_filter_status),ExactMatch=true,
            ProgressFrom = AdvancedSearchPanel.ReadNumber(_filter_progress_from, "Tiến độ từ"),
            ProgressTo = AdvancedSearchPanel.ReadNumber(_filter_progress_to, "Tiến độ đến"),
            ScoreFrom = AdvancedSearchPanel.ReadNumber(_filter_score_from, "Điểm từ"),
            ScoreTo = AdvancedSearchPanel.ReadNumber(_filter_score_to, "Điểm đến"),
            AssignedFrom = OptionalDate(_filter_assigned_from),
            AssignedTo = OptionalDate(_filter_assigned_to),
            MatchAny = _advanced_search.MatchAny,
            ExcludeMatches = _advanced_search.ExcludeMatches
        };
        _ = _service.SearchFiltered(_items, filter);
        _applied_filter = filter;
    }

    protected override void ClearAdvancedFilter() => _applied_filter = null;

    protected override void FillInputs()
    {
        if (_grid.CurrentRow?.DataBoundItem is not Assignment item) return;
        _selected_id = item.Id;
        _task_id_box.SelectedValue = item.TaskId;
        _employee_id_box.SelectedValue = item.EmployeeId;
        SetDate(_assigned_date_box, item.AssignedDate);
        SetDate(_start_date_box, item.StartDate);
        SetDate(_deadline_box, item.Deadline);
        SetDate(_completed_date_box, item.CompletedDate);
        _completion_percentage_box.Value = item.CompletionPercentage;
        _contribution_score_box.Value = item.ContributionScore;
        _status_box.Text = item.Status;
        _notes_box.Text = item.Notes;
    }

    protected override void ClearInputs()
    {
        _task_id_box.SelectedIndex = -1;
        _employee_id_box.SelectedIndex = -1;
        SetDate(_assigned_date_box, DateTime.Today);
        SetDate(_start_date_box, DateTime.Today);
        SetDate(_deadline_box, DateTime.Today);
        SetDate(_completed_date_box, null);
        _completion_percentage_box.Value = 0;
        _contribution_score_box.Value = 0;
        _status_box.Text = "Chưa bắt đầu";
        _notes_box.Text = "";
    }

    protected override Task<string> SaveRecordAsync()
    {
        // GUI đọc ô nhập; BUS chịu trách nhiệm kiểm tra trước khi lưu.
        var item = new Assignment
        {
            Id = _selected_id,
            TaskId = ChoiceId(_task_id_box),
            EmployeeId = ChoiceId(_employee_id_box),
            AssignedDate = _assigned_date_box.Value.Date,
            StartDate = _start_date_box.Value.Date,
            Deadline = _deadline_box.Value.Date,
            CompletedDate = OptionalDate(_completed_date_box),
            CompletionPercentage = _completion_percentage_box.Value,
            ContributionScore = _contribution_score_box.Value,
            Status = _status_box.Text,
            Notes = _notes_box.Text,
        };
        return _service.SaveAsync(item);
    }

    protected override Task DeleteRecordAsync()
    {
        return _service.DeleteAsync(_selected_id);
    }
}
