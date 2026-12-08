using System.Collections;
using BUS;
using DAO;

namespace GUI;

public sealed class ProjectTaskForm : ActionManagementFormBase
{
    private readonly ProjectTaskBUS _service;
    private readonly ProjectDetailBUS _details;
    private readonly AssignmentBUS _assignments;
    private readonly string? _fixed_detail_id;
    private ArrayList _items = new();
    private ProjectTaskSearchFilter? _applied_filter;
    private readonly TextBox _filter_project_code = new() { Name = "FilterProjectId", PlaceholderText = "VD: DA001", MaxLength = 25 };
    private readonly TextBox _filter_detail_code = new() { Name = "FilterProjectDetailId", PlaceholderText = "VD: CTDA001", MaxLength = 25 };
    private readonly TextBox _filter_code = new() {PlaceholderText="VD: CVIEC001"}, _filter_name = new() {PlaceholderText="VD: Kiểm thử"};
    private readonly ComboBox _filter_type=SearchLayoutHelper.CreateList(), _filter_priority=SearchLayoutHelper.CreateList(), _filter_status=SearchLayoutHelper.CreateList();
    private readonly TextBox _filter_progress_from = new() { PlaceholderText = "Không giới hạn (0–100)" };
    private readonly TextBox _filter_progress_to = new() { PlaceholderText = "Không giới hạn (0–100)" };
    private readonly DateTimePicker _filter_start_from = DateBox(true), _filter_start_to = DateBox(true);

    private readonly ComboBox _project_detail_id_box = ChoiceBox();
    private readonly TextBox _name_box = new() { MaxLength = 200 };
    private readonly TextBox _description_box = new() { MaxLength = 2000 };
    private readonly TextBox _type_box = new() { MaxLength = 100 };
    private readonly TextBox _priority_box = new() { MaxLength = 50 };
    private readonly DateTimePicker _start_date_box = DateBox(false);
    private readonly DateTimePicker _deadline_box = DateBox(false);
    private readonly DateTimePicker _completed_date_box = DateBox(true);
    private readonly NumericUpDown _estimated_hours_box = NumberBox(99999999.99m);
    private readonly NumericUpDown _completion_percentage_box = NumberBox(100);
    private readonly TextBox _status_box = new() { MaxLength = 50 };
    private readonly TextBox _notes_box = new() { MaxLength = 2000 };

    public ProjectTaskForm(ProjectTaskBUS service, ProjectDetailBUS details, AssignmentBUS assignments, string? detail_id = null)
        : base("Quản lý công việc", "công việc")
    {
        _service = service;
        _details = details;
        _assignments = assignments;
        _fixed_detail_id = detail_id;
        if(_fixed_detail_id is not null) Text=$"Công việc thuộc chi tiết {_fixed_detail_id}";
        _search_box.PlaceholderText = "Tìm mã dự án (DA001), mã/tên công việc, trạng thái...";

        AddField("Chi tiết dự án", _project_detail_id_box);
        AddField("Tên công việc", _name_box);
        AddField("Mô tả", _description_box);
        AddField("Loại công việc", _type_box);
        AddField("Mức độ ưu tiên", _priority_box);
        AddField("Ngày bắt đầu", _start_date_box);
        AddField("Hạn hoàn thành", _deadline_box);
        AddField("Ngày hoàn thành", _completed_date_box);
        AddField("Số giờ dự kiến", _estimated_hours_box);
        AddField("Tiến độ (%)", _completion_percentage_box);
        AddField("Trạng thái", _status_box);
        AddField("Ghi chú", _notes_box);

        AddColumn(nameof(ProjectTask.Id), "Mã", null);
        AddColumn(nameof(ProjectTask.Name), "Tên công việc", null);
        AddColumn(nameof(ProjectTask.ProjectName), "Dự án", null);
        AddColumn(nameof(ProjectTask.ProjectDetailId), "Chi tiết dự án", null);
        AddColumn(nameof(ProjectTask.Status), "Trạng thái", null);
        AddColumn(nameof(ProjectTask.CompletionPercentage), "Tiến độ (%)", "N2");
        AddColumn(nameof(ProjectTask.Priority), "Mức độ ưu tiên", null);
        AddColumn(nameof(ProjectTask.StartDate), "Ngày bắt đầu", "dd/MM/yyyy");
        AddColumn(nameof(ProjectTask.Deadline), "Hạn hoàn thành", "dd/MM/yyyy");
        AddColumn(nameof(ProjectTask.CompletedDate), "Ngày hoàn thành", "dd/MM/yyyy");
        AddColumn(nameof(ProjectTask.EstimatedHours), "Số giờ dự kiến", "N2");
        AddColumn(nameof(ProjectTask.Type), "Loại công việc", null);
        AddColumn(nameof(ProjectTask.Description), "Mô tả", null);
        AddColumn(nameof(ProjectTask.Notes), "Ghi chú", null);
        _advanced_search.AddField("Mã công việc:", _filter_code);
        _advanced_search.AddField("Tên công việc:", _filter_name);
        _advanced_search.AddField("Mã dự án:", _filter_project_code);
        _advanced_search.AddField("Mã chi tiết dự án:", _filter_detail_code);
        _advanced_search.AddField("Trạng thái:", _filter_status);
        _advanced_search.AddField("Loại công việc:", _filter_type);
        _advanced_search.AddField("Mức ưu tiên:", _filter_priority);
        _advanced_search.AddField("Tiến độ từ/đến (%):", AdvancedSearchPanel.AddField(_filter_progress_from,_filter_progress_to));
        _advanced_search.AddField("Bắt đầu từ/đến:", AdvancedSearchPanel.AddField(_filter_start_from,_filter_start_to));
        _filter_start_from.Checked = _filter_start_to.Checked = false;
        AddRecordDetails<ProjectTask>(ShowTaskDetailsAsync);
    }

    private async Task ShowTaskDetailsAsync(ProjectTask task)
    {
        var assignments = await _assignments.GetAllAsync();
        if (IsDisposed) return;
        using var dialog = ProjectRecordDetailsDialog.ForTask(task, assignments
            .Where(item => string.Equals(item.TaskId, task.Id, StringComparison.OrdinalIgnoreCase)).ToList());
        dialog.ShowDialog(this);
    }

    protected override Task<string> GetNextIdPreviewAsync() => _service.GetNextIdPreviewAsync();

    protected override async Task LoadRecordsAsync()
    {
        var details = await _details.GetAllAsync();
        if(_fixed_detail_id is not null)
        {
            details=details.Where(item=>string.Equals(item.Id,_fixed_detail_id,StringComparison.OrdinalIgnoreCase)).ToList();
            if(details.Count!=1)throw new InvalidOperationException("Chi tiết dự án đã chọn không còn tồn tại. Hãy tải lại form Main–Sub.");
        }
        var choices = details.Select(item => new LookupItem
        {
            Id = item.Id,
            Name = $"Chi tiết #{item.Id} - {item.ProjectName}"
        }).ToList();
        BindChoices(_project_detail_id_box, choices);
        _items = new ArrayList((await _service.GetAllAsync()).Where(item=>_fixed_detail_id is null
            || string.Equals(item.ProjectDetailId,_fixed_detail_id,StringComparison.OrdinalIgnoreCase)).ToList());
        var tasks=_items.Cast<ProjectTask>().ToList();
        SearchLayoutHelper.Load(_filter_status,tasks.Select(m=>m.Status));
        SearchLayoutHelper.Load(_filter_type,tasks.Select(m=>m.Type));
        SearchLayoutHelper.Load(_filter_priority,tasks.Select(m=>m.Priority));
    }

    protected override void ApplySearch()
    {
        var source = _applied_filter is null ? _items : new ArrayList(_service.SearchFiltered(_items, _applied_filter));
        _grid.DataSource = _service.Search(source, _search_box.Text);
    }

    protected override void SetAdvancedFilter()
    {
        var filter = new ProjectTaskSearchFilter
        {
            Id = _filter_code.Text,
            Name = _filter_name.Text,
            ProjectId = _filter_project_code.Text,
            ProjectDetailId = _filter_detail_code.Text,
            Type = SearchLayoutHelper.Value(_filter_type),
            Priority = SearchLayoutHelper.Value(_filter_priority),
            Status = SearchLayoutHelper.Value(_filter_status),ExactMatch=true,
            ProgressFrom = AdvancedSearchPanel.ReadNumber(_filter_progress_from, "Tiến độ từ"),
            ProgressTo = AdvancedSearchPanel.ReadNumber(_filter_progress_to, "Tiến độ đến"),
            StartFrom = OptionalDate(_filter_start_from),
            StartTo = OptionalDate(_filter_start_to),
            MatchAny = _advanced_search.MatchAny,
            ExcludeMatches = _advanced_search.ExcludeMatches
        };
        _ = _service.SearchFiltered(_items, filter);
        _applied_filter = filter;
    }

    protected override void ClearAdvancedFilter() => _applied_filter = null;

    protected override void FillInputs()
    {
        if (_grid.CurrentRow?.DataBoundItem is not ProjectTask item) return;
        _selected_id = item.Id;
        _project_detail_id_box.SelectedValue = item.ProjectDetailId;
        _name_box.Text = item.Name;
        _description_box.Text = item.Description;
        _type_box.Text = item.Type;
        _priority_box.Text = item.Priority;
        SetDate(_start_date_box, item.StartDate);
        SetDate(_deadline_box, item.Deadline);
        SetDate(_completed_date_box, item.CompletedDate);
        _estimated_hours_box.Value = item.EstimatedHours;
        _completion_percentage_box.Value = item.CompletionPercentage;
        _status_box.Text = item.Status;
        _notes_box.Text = item.Notes;
    }

    protected override void ClearInputs()
    {
        if(_fixed_detail_id is not null && _project_detail_id_box.Items.Count>0) _project_detail_id_box.SelectedValue=_fixed_detail_id;
        else _project_detail_id_box.SelectedIndex = -1;
        _name_box.Text = "";
        _description_box.Text = "";
        _type_box.Text = "";
        _priority_box.Text = "";
        SetDate(_start_date_box, DateTime.Today);
        SetDate(_deadline_box, DateTime.Today);
        SetDate(_completed_date_box, null);
        _estimated_hours_box.Value = 0;
        _completion_percentage_box.Value = 0;
        _status_box.Text = "Chưa bắt đầu";
        _notes_box.Text = "";
    }

    protected override Task<string> SaveRecordAsync()
    {
        if(_fixed_detail_id is not null && !string.Equals(ChoiceId(_project_detail_id_box),_fixed_detail_id,StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Công việc phải thuộc mã chi tiết đang mở từ Main–Sub.");
        // GUI đọc ô nhập; BUS chịu trách nhiệm kiểm tra trước khi lưu.
        var item = new ProjectTask
        {
            Id = _selected_id,
            ProjectDetailId = ChoiceId(_project_detail_id_box),
            Name = _name_box.Text,
            Description = _description_box.Text,
            Type = _type_box.Text,
            Priority = _priority_box.Text,
            StartDate = _start_date_box.Value.Date,
            Deadline = _deadline_box.Value.Date,
            CompletedDate = OptionalDate(_completed_date_box),
            EstimatedHours = _estimated_hours_box.Value,
            CompletionPercentage = _completion_percentage_box.Value,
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
