using System.Collections;
using BUS;
using DAO;

namespace GUI;

// GUI riêng của trạng thái chấm công: chỉ nhận dữ liệu và gọi BUS.
public sealed class AttendanceStatusForm : ActionManagementFormBase
{
    private readonly AttendanceStatusBUS _service;
    private readonly TextBox _status_name = new() { MaxLength = 50 };
    private readonly TextBox _description = new() { MaxLength = 500 };
    private ArrayList _records = [];
    private AttendanceStatusSearchFilter? _applied_filter;
    private readonly TextBox _filter_code = new() {PlaceholderText="VD: TTCC001"}, _filter_description = new() {PlaceholderText="VD: nghỉ phép"};
    private readonly ComboBox _filter_name=SearchLayoutHelper.CreateList();

    public AttendanceStatusForm(AttendanceStatusBUS service)
        : base("Trạng thái chấm công", "trạng thái chấm công")
    {
        _service = service;
        _advanced_search.HintText = "Tìm kiếm nâng cao";
        AddField("Tên trạng thái", _status_name);
        AddField("Mô tả", _description);
        AddColumn(nameof(AttendanceStatusInfo.Id), "Mã trạng thái");
        AddColumn(nameof(AttendanceStatusInfo.AttendanceStatus), "Trạng thái");
        AddColumn(nameof(AttendanceStatusInfo.Description), "Mô tả");
        _advanced_search.AddField("Mã trạng thái:", _filter_code);
        _advanced_search.AddField("Tên trạng thái:", _filter_name);
        _advanced_search.AddField("Mô tả:", _filter_description);
    }

    protected override Task<string> GetNextIdPreviewAsync() => _service.GetNextIdPreviewAsync();

    protected override async Task LoadRecordsAsync()
    {
        _records = new ArrayList(await _service.GetAllAsync());
        SearchLayoutHelper.Load(_filter_name,_records.Cast<AttendanceStatusInfo>().Select(m=>m.AttendanceStatus));
    }

    protected override void ApplySearch()
    {
        var source = _applied_filter is null ? _records : new ArrayList(_service.SearchFiltered(_records, _applied_filter));
        _grid.DataSource = _service.Search(source, _search_box.Text);
    }

    protected override void SetAdvancedFilter()
    {
        var filter = new AttendanceStatusSearchFilter
        {
            Id = _filter_code.Text,
            Name = SearchLayoutHelper.Value(_filter_name),ExactMatch=true,
            Description = _filter_description.Text,
            MatchAny = _advanced_search.MatchAny,
            ExcludeMatches = _advanced_search.ExcludeMatches
        };
        _ = _service.SearchFiltered(_records, filter);
        _applied_filter = filter;
    }

    protected override void ClearAdvancedFilter() => _applied_filter = null;

    protected override void FillInputs()
    {
        if (_grid.CurrentRow?.DataBoundItem is not AttendanceStatusInfo item)
            return;

        _selected_id = item.Id;
        _status_name.Text = item.AttendanceStatus;
        _description.Text = item.Description;
    }

    protected override void ClearInputs()
    {
        _status_name.Clear();
        _description.Clear();
    }

    protected override Task<string> SaveRecordAsync() => _service.SaveAsync(new AttendanceStatusInfo
    {
        Id = _selected_id,
        AttendanceStatus = _status_name.Text,
        Description = _description.Text
    });

    protected override Task DeleteRecordAsync() => _service.DeleteAsync(_selected_id);
}
