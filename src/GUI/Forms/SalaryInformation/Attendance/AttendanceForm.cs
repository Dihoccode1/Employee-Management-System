using System.Collections;
using BUS.HumanResources.Employees;
using BUS.SalaryInformation.Attendance;
using BUS.Settings;
using DTO.HumanResources.Employees;
using DTO.SalaryInformation.Attendance;
using DTO.SalaryInformation.AttendanceStatuses;
using GUI.Forms.Lookups;

namespace GUI.Forms.SalaryInformation.Attendance;

// Hiển thị và nhận thao tác chấm công qua AttendanceService.cs.
public sealed class AttendanceForm : Form
{
    private readonly AttendanceService _attendance_service;
    private readonly EmployeeService _employee_service;
    private readonly SystemParameterService? _parameter_service;
    private readonly TableLayoutPanel _layout = new() { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
    private readonly ListView _status_list = CreateListView();
    private readonly ListView _attendance_list = CreateListView();
    private readonly TextBox _status_search = new() { Width = 200, PlaceholderText = "Tìm trạng thái" };
    private readonly TextBox _record_search = new() { Width = 240, PlaceholderText = "Tìm nhân viên hoặc ngày" };
    private readonly Label _parameter_label = new() { AutoSize = true, ForeColor = Color.DimGray, Margin = new Padding(8, 7, 0, 0) };
    private readonly TextBox _status_name = new() { Width = 220, MaxLength = 50 };
    private readonly TextBox _status_description = new() { Width = 440, MaxLength = 500 };
    private readonly TextBox _employee_name = new() { Width = 205, ReadOnly = true };
    private readonly DateTimePicker _work_date = new() { Width = 115, Format = DateTimePickerFormat.Short };
    private readonly DateTimePicker _check_in = CreateTimePicker();
    private readonly DateTimePicker _check_out = CreateTimePicker();
    private ArrayList _statuses = [];
    private ArrayList _records = [];
    private int _editing_status_id;
    private int _editing_record_id;
    private int _employee_id;
    private bool _rendering;
    private bool _busy;

    // TƯ DUY: Nhận service hoặc cấu hình cần thiết để mở màn hình chấm công.
    public AttendanceForm(AttendanceService attendance_service, EmployeeService employee_service, SystemParameterService? parameter_service = null)
    {
        // Bước 1: Chuẩn bị vùng nhập và vùng hiển thị chấm công trước khi nhận thao tác.
        _attendance_service = attendance_service;
        _employee_service = employee_service;
        _parameter_service = parameter_service;
        Text = "Quản lý chấm công";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1100, 740);
        MinimumSize = new Size(900, 620);
        AutoScaleMode = AutoScaleMode.Font;

        BuildLayout();
        _status_search.TextChanged += (_, _) => RenderStatuses(SelectedStatusId());
        _record_search.TextChanged += (_, _) => RenderRecords();
        _status_list.SelectedIndexChanged += (_, _) =>
        {
            if (!_rendering)
                ShowSelectedStatus();
        };
        _attendance_list.SelectedIndexChanged += (_, _) =>
        {
            if (!_rendering)
                ShowSelectedRecord();
        };
        Shown += async (_, _) => await RunAsync(() => ReloadAsync());
        FormClosing += (_, args) => args.Cancel = _busy;
    }

    // TƯ DUY: Sắp xếp các control thành cửa sổ làm việc.
    private void BuildLayout()
    {
        // Bước 1: Chuẩn bị bố cục để vùng nhập liệu và danh sách xuất hiện đúng vị trí.
        InitializeColumns();

        GroupBox statusSection = BuildStatusSection();
        GroupBox recordSection = BuildRecordSection();

        _layout.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        _layout.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        _layout.Controls.Add(statusSection, 0, 0);
        _layout.Controls.Add(recordSection, 0, 1);
        Controls.Add(_layout);
    }

    // TƯ DUY: Tải lại dữ liệu nguồn để cập nhật màn hình chấm công.
    private async Task ReloadAsync(int status_id = 0, int record_id = 0)
    {
        // Bước 1: Lấy dữ liệu theo yêu cầu hiện tại trước khi hiển thị và khôi phục lựa chọn.
        if (_parameter_service is not null)
        {
            int work_days = await _parameter_service.GetIntValueAsync("STANDARD_WORK_DAYS", 26);
            decimal work_hours = await _parameter_service.GetDecimalValueAsync("STANDARD_WORK_HOURS", 8m);
            _parameter_label.Text = $"(Công chuẩn: {work_days} ngày/tháng · {work_hours:0.##} giờ/ngày)";
        }

        // Nạp cả hai danh sách trước khi thay dữ liệu đang hiển thị.
        List<AttendanceStatusDto> statuses = await _attendance_service.GetStatusesAsync();
        List<AttendanceDto> records = await _attendance_service.GetRecordsAsync();
        _statuses = new ArrayList(statuses);
        _records = new ArrayList(records);
        RenderStatuses(status_id, record_id);
    }

    // TƯ DUY: Đọc lựa chọn hiện tại và trả về Id hoặc ngày tương ứng.
    private int SelectedStatusId()
    {
        // Bước 1: Xét trạng thái chưa chọn để dùng giá trị dự phòng đúng quy ước.
        return _status_list.SelectedItems.Count == 1 &&
        _status_list.SelectedItems[0].Tag is AttendanceStatusDto status ? status.Id : 0;
    }

    // TƯ DUY: Cập nhật danh sách hiển thị từ dữ liệu nguồn và lựa chọn hiện tại.
    private void RenderStatuses(int status_id, int record_id = 0)
    {
        // Bước 1: Tạo các dòng theo thứ tự đã lọc và giữ dữ liệu gốc để xử lý khi chọn.
        _rendering = true;
        _status_list.BeginUpdate();
        try
        {
            _status_list.Items.Clear();
            ListViewItem? preferred_item = null;
            foreach (AttendanceStatusDto status in _attendance_service.SearchStatuses(_statuses, _status_search.Text))
            {
                var item = new ListViewItem([status.Id.ToString(), status.AttendanceStatus, status.Description]) { Tag = status };
                _status_list.Items.Add(item);
                if (status.Id == status_id)
                    preferred_item = item;
            }

            if (preferred_item is null && _status_list.Items.Count > 0)
                preferred_item = _status_list.Items[0];
            if (preferred_item is not null)
                preferred_item.Selected = true;
        }
        finally
        {
            _status_list.EndUpdate();
            _rendering = false;
        }
        ShowSelectedStatus(record_id);
    }

    // TƯ DUY: Chuyển dữ liệu của dòng đã chọn vào vùng nhập hoặc danh sách liên quan.
    private void ShowSelectedStatus(int record_id = 0)
    {
        // Bước 1: Kiểm tra lựa chọn hợp lệ trước khi đưa thông tin lên form.
        ClearStatusEditor();
        if (_status_list.SelectedItems.Count == 1 &&
            _status_list.SelectedItems[0].Tag is AttendanceStatusDto status)
        {
            _editing_status_id = status.Id;
            _status_name.Text = status.AttendanceStatus;
            _status_description.Text = status.Description;
        }

        // ListView con chỉ hiển thị các bản ghi thuộc mã của ListView cha.
        RenderRecords(record_id);
    }

    // TƯ DUY: Cập nhật danh sách hiển thị từ dữ liệu nguồn và lựa chọn hiện tại.
    private void RenderRecords(int record_id = 0)
    {
        // Bước 1: Tạo các dòng theo thứ tự đã lọc và giữ dữ liệu gốc để xử lý khi chọn.
        _rendering = true;
        _attendance_list.BeginUpdate();
        try
        {
            _attendance_list.Items.Clear();
            foreach (AttendanceDto record in _attendance_service.SearchRecords(_records, SelectedStatusId(), _record_search.Text))
            {
                var item = new ListViewItem([
                    record.Id.ToString(),
                    $"{record.EmployeeCode} · {record.EmployeeName}",
                    record.WorkDate.ToString("dd/MM/yyyy"),
                    record.CheckIn.ToString(@"hh\:mm\:ss"),
                    record.CheckOut.ToString(@"hh\:mm\:ss"),
                    record.AttendanceStatus
                ]) { Tag = record };
                _attendance_list.Items.Add(item);
                if (record.Id == record_id)
                    item.Selected = true;
            }
        }
        finally
        {
            _attendance_list.EndUpdate();
            _rendering = false;
        }
        ShowSelectedRecord();
    }

    // TƯ DUY: Chuyển dữ liệu của dòng đã chọn vào vùng nhập hoặc danh sách liên quan.
    private void ShowSelectedRecord()
    {
        // Bước 1: Kiểm tra lựa chọn hợp lệ trước khi đưa thông tin lên form.
        ClearRecordEditor();
        if (_attendance_list.SelectedItems.Count != 1 ||
            _attendance_list.SelectedItems[0].Tag is not AttendanceDto record)
            return;

        _editing_record_id = record.Id;
        _employee_id = record.EmployeeId;
        _employee_name.Text = $"{record.EmployeeCode} · {record.EmployeeName}";
        _work_date.Value = record.WorkDate;
        _check_in.Value = DateTime.Today.Add(record.CheckIn);
        _check_out.Value = DateTime.Today.Add(record.CheckOut);
    }

    // TƯ DUY: Đặt lại vùng nhập để chuẩn bị cho một bản ghi mới.
    private void ClearStatusEditor()
    {
        // Bước 1: Xóa lựa chọn cũ và phục hồi các giá trị mặc định.
        _editing_status_id = 0;
        _status_name.Clear();
        _status_description.Clear();
    }

    // TƯ DUY: Đặt lại vùng nhập để chuẩn bị cho một bản ghi mới.
    private void ClearRecordEditor()
    {
        // Bước 1: Xóa lựa chọn cũ và phục hồi các giá trị mặc định.
        _editing_record_id = 0;
        _employee_id = 0;
        _employee_name.Clear();
        _work_date.Value = DateTime.Today;
        _check_in.Value = DateTime.Today;
        _check_out.Value = DateTime.Today;
    }

    // TƯ DUY: Mở hộp thoại tra cứu và cập nhật vùng nhập nếu người dùng chọn.
    private async Task PickEmployeeAsync()
    {
        // Bước 1: Tải danh sách cần chọn trước khi mở hộp thoại.
        using var lookup = new EmployeeLookupForm(_employee_service, await _employee_service.GetAllAsync());
        if (lookup.ShowDialog(this) != DialogResult.OK)
            return;

        EmployeeDto? employee = EmployeeLookupForm.TakeSelection();
        if (employee is null)
            return;

        _employee_id = employee.Id;
        _employee_name.Text = $"{employee.EmployeeCode} · {employee.FullName}";
    }

    // TƯ DUY: Nhận dữ liệu hiện tại và trả về kết quả lưu bản ghi.
    private async Task SaveStatusAsync()
    {
        // Bước 1: Chuẩn bị các trường cần lưu, dùng mã bản ghi để phân biệt thêm và sửa.
        int saved_id = await _attendance_service.SaveStatusAsync(new AttendanceStatusDto
        {
            Id = _editing_status_id,
            AttendanceStatus = _status_name.Text,
            Description = _status_description.Text
        });
        _editing_status_id = saved_id;
        await ReloadAsync(saved_id);
    }

    // TƯ DUY: Nhận dữ liệu hiện tại và trả về kết quả lưu bản ghi.
    private async Task SaveRecordAsync()
    {
        // Bước 1: Chuẩn bị các trường cần lưu, dùng mã bản ghi để phân biệt thêm và sửa.
        int status_id = SelectedStatusId();
        int saved_id = await _attendance_service.SaveRecordAsync(new AttendanceDto
        {
            Id = _editing_record_id,
            EmployeeId = _employee_id,
            AttendanceStatusId = status_id,
            WorkDate = _work_date.Value.Date,
            CheckIn = _check_in.Value.TimeOfDay,
            CheckOut = _check_out.Value.TimeOfDay
        });
        _editing_record_id = saved_id;
        await ReloadAsync(status_id, saved_id);
    }

    // TƯ DUY: Nhận hoặc lấy mã trạng thái và thực hiện xóa.
    private async Task DeleteStatusAsync()
    {
        // Bước 1: Xác định trạng thái đang chọn trước khi gửi lệnh xóa.
        if (_editing_status_id <= 0)
            throw new ArgumentException("Hãy chọn trạng thái cần xóa.");
        if (!ConfirmDelete("Xóa trạng thái đang chọn?"))
            return;

        await _attendance_service.DeleteStatusAsync(_editing_status_id);
        ClearStatusEditor();
        await ReloadAsync();
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa chấm công.
    private async Task DeleteRecordAsync()
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        if (_editing_record_id <= 0)
            throw new ArgumentException("Hãy chọn bản ghi chấm công cần xóa.");
        if (!ConfirmDelete("Xóa bản ghi chấm công đang chọn?"))
            return;

        await _attendance_service.DeleteRecordAsync(_editing_record_id);
        ClearRecordEditor();
        await ReloadAsync(SelectedStatusId());
    }

    // TƯ DUY: Hỏi người dùng có đồng ý xóa và trả về kết quả xác nhận.
    private bool ConfirmDelete(string message)
    {
        // Bước 1: Chỉ xác nhận khi người dùng chọn nút đồng ý.
        return MessageBox.Show(this, message, "Xác nhận xóa", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    }

    // TƯ DUY: Nhận nội dung cùng thao tác và thêm nút vào giao diện.
    private void AddButton(FlowLayoutPanel row, string text, Func<Task> action)
    {
        // Bước 1: Gắn sự kiện để thao tác chạy khi người dùng bấm.
        var button = new Button { Text = text, AutoSize = true };
        button.Click += async (_, _) => await RunAsync(action);
        row.Controls.Add(button);
    }

    // TƯ DUY: Nhận tác vụ của form và chạy cùng cơ chế báo lỗi.
    private async Task RunAsync(Func<Task> action)
    {
        // Bước 1: Thực thi tác vụ và chuyển lỗi thành phản hồi cho người dùng.
        _busy = true;
        _layout.Enabled = false;
        try
        {
            await action();
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            MessageBox.Show(this, exception.Message, "Kiểm tra dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception)
        {
            MessageBox.Show(this, "Kiểm tra kết nối SQL Server và script 05_SalaryInformation.sql.",
                "Không thể truy cập dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _layout.Enabled = true;
            _busy = false;
        }
    }

    // TƯ DUY: Khởi tạo hoặc gắn thành phần trình bày theo thông tin đã truyền.
    private static ListView CreateListView()
    {
        // Bước 1: Thiết lập thứ tự, định dạng và vị trí để các trường hiển thị nhất quán.
        return new()
    {
        Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, MultiSelect = false, HideSelection = false
    };
    }

    // TƯ DUY: Khởi tạo hoặc gắn thành phần trình bày theo thông tin đã truyền.
    private static DateTimePicker CreateTimePicker()
    {
        // Bước 1: Thiết lập thứ tự, định dạng và vị trí để các trường hiển thị nhất quán.
        return new()
    {
        Width = 100, Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm:ss", ShowUpDown = true
    };
    }

    // TƯ DUY: Khởi tạo hoặc gắn thành phần trình bày theo thông tin đã truyền.
    private static FlowLayoutPanel CreateRow()
    {
        // Bước 1: Thiết lập thứ tự, định dạng và vị trí để các trường hiển thị nhất quán.
        return new()
    {
        Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(4)
    };
    }

    // TƯ DUY: Khởi tạo hoặc gắn thành phần trình bày theo thông tin đã truyền.
    private static void AddField(FlowLayoutPanel row, string caption, Control input)
    {
        // Bước 1: Thiết lập thứ tự, định dạng và vị trí để các trường hiển thị nhất quán.
        row.Controls.Add(new Label { Text = caption, AutoSize = true, Margin = new Padding(6, 7, 3, 0) });
        row.Controls.Add(input);
    }

    // TƯ DUY: Khởi tạo hoặc gắn thành phần trình bày theo thông tin đã truyền.
    private static GroupBox CreateSection(string title, FlowLayoutPanel actions, FlowLayoutPanel fields, ListView list)
    {
        // Bước 1: Thiết lập thứ tự, định dạng và vị trí để các trường hiển thị nhất quán.
        var group = new GroupBox { Text = title, Dock = DockStyle.Fill, Padding = new Padding(8) };
        var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        content.Controls.Add(actions, 0, 0);
        content.Controls.Add(fields, 0, 1);
        content.Controls.Add(list, 0, 2);
        group.Controls.Add(content);
        return group;
    }

    // TƯ DUY: Đặt cột cho bảng trạng thái và bản ghi chấm công.
    private void InitializeColumns()
    {
        // Bước 1: Dùng tiêu đề và độ rộng phù hợp với từng loại dữ liệu.
        _status_list.Columns.Add("Mã", 75);
        _status_list.Columns.Add("Trạng thái", 230);
        _status_list.Columns.Add("Mô tả", 580);

        _attendance_list.Columns.Add("Mã", 70);
        _attendance_list.Columns.Add("Nhân viên", 285);
        _attendance_list.Columns.Add("Ngày", 110);
        _attendance_list.Columns.Add("Giờ vào", 95);
        _attendance_list.Columns.Add("Giờ ra", 95);
        _attendance_list.Columns.Add("Trạng thái khi lưu", 190);
    }

    // TƯ DUY: Trả về khung quản lý trạng thái chấm công.
    private GroupBox BuildStatusSection()
    {
        // Bước 1: Gắn các nút và ô nhập liên quan tới trạng thái.
        var status_actions = CreateRow();
        status_actions.Controls.Add(_status_search);
        AddButton(status_actions, "Tải lại", () => ReloadAsync(SelectedStatusId()));
        AddButton(status_actions, "Thêm trạng thái", () =>
        {
            _status_list.SelectedItems.Clear();
            ClearStatusEditor();
            return Task.CompletedTask;
        });
        AddButton(status_actions, "Lưu trạng thái", SaveStatusAsync);
        AddButton(status_actions, "Xóa trạng thái", DeleteStatusAsync);

        var status_fields = CreateRow();
        AddField(status_fields, "Tên trạng thái", _status_name);
        AddField(status_fields, "Mô tả", _status_description);
        return CreateSection("Trạng thái chấm công", status_actions, status_fields, _status_list);
    }

    // TƯ DUY: Trả về khung quản lý các bản ghi của trạng thái đang chọn.
    private GroupBox BuildRecordSection()
    {
        // Bước 1: Gắn các nút thao tác và ô nhập nhân viên, ngày, giờ.
        var record_actions = CreateRow();
        record_actions.Controls.Add(_record_search);
        AddButton(record_actions, "Thêm chấm công", () =>
        {
            _attendance_list.SelectedItems.Clear();
            ClearRecordEditor();
            return Task.CompletedTask;
        });
        AddButton(record_actions, "Lưu chấm công", SaveRecordAsync);
        AddButton(record_actions, "Xóa chấm công", DeleteRecordAsync);
        record_actions.Controls.Add(_parameter_label);

        var record_fields = CreateRow();
        AddField(record_fields, "Nhân viên", _employee_name);
        AddButton(record_fields, "…", PickEmployeeAsync);
        AddField(record_fields, "Ngày", _work_date);
        AddField(record_fields, "Giờ vào", _check_in);
        AddField(record_fields, "Giờ ra", _check_out);
        return CreateSection("Chấm công theo trạng thái đang chọn", record_actions, record_fields, _attendance_list);
    }
}
