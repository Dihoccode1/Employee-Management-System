using System.Collections;
using BUS;
using BUS.Common;
using DTO.SalaryInformation.AttendanceStatuses;
using GUI.Common;

namespace GUI;

// GUI riêng cho trạng thái chấm công. Mọi kiểm tra và thao tác dữ liệu đi qua BUS.
public sealed class AttendanceStatusForm : ManagementFormBase
{
    private readonly AttendanceStatusService _service;
    private readonly TextBox _status_name = new() { MaxLength = 50 };
    private readonly TextBox _description = new() { MaxLength = 500 };
    private ArrayList _records = [];

    public AttendanceStatusForm(AttendanceStatusService service)
        : base("Trạng thái chấm công", "05_SalaryInformation.sql")
    {
        _service = service;
        AddField("Tên trạng thái", _status_name);
        AddField("Mô tả", _description);
        AddColumn(nameof(AttendanceStatusDto.Id), "Mã trạng thái");
        AddColumn(nameof(AttendanceStatusDto.AttendanceStatus), "Trạng thái");
        AddColumn(nameof(AttendanceStatusDto.Description), "Mô tả");
    }

    protected override async Task LoadRecordsAsync() =>
        _records = new ArrayList(await _service.GetAllAsync());

    protected override void ApplySearch() =>
        Grid.DataSource = _service.Search(_records, SearchBox.Text);

    protected override void FillInputs()
    {
        if (Grid.CurrentRow?.DataBoundItem is not AttendanceStatusDto item)
            return;

        SelectedId = item.Id;
        _status_name.Text = item.AttendanceStatus;
        _description.Text = item.Description;
    }

    protected override void ClearInputs()
    {
        _status_name.Clear();
        _description.Clear();
    }

    protected override Task<int> SaveRecordAsync() => _service.SaveAsync(new AttendanceStatusDto
    {
        Id = SelectedId,
        AttendanceStatus = _status_name.Text,
        Description = _description.Text
    });

    protected override Task DeleteRecordAsync() => _service.DeleteAsync(SelectedId);
}
