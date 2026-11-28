using DTO.ProjectManagement;

namespace GUI.Forms.ProjectManagement;

// Phần giao diện dùng chung: các form con chỉ khai báo ô nhập và gọi BUS.
// Chia sẻ hành vi nạp dữ liệu, nhập và xem danh sách cho các form quản lý dự án và lương.
public abstract class ManagementFormBase : Form
{
    protected readonly DataGridView Grid = new();
    protected readonly TextBox SearchBox = new();
    protected readonly Panel ExtraToolbarPanel = new() { Dock = DockStyle.Fill, Visible = false };
    protected int SelectedId;
    private readonly TableLayoutPanel _editor = new();
    private readonly TableLayoutPanel _layout = new() { Dock = DockStyle.Fill, RowCount = 5, ColumnCount = 1 };
    private readonly FlowLayoutPanel _toolbar = new();
    private readonly Label _recordLabel = new();
    private readonly Label _messageLabel = new();
    private bool _isLoading;
    private readonly string _database_script;

    // TƯ DUY: Nhận tên màn hình và tên script để khởi tạo vùng chỉnh sửa dùng chung.
    protected ManagementFormBase(string title, string database_script = "03_ProjectManagement.sql")
    {
        // Bước 1: Đặt thông số cửa sổ và gắn các phần giao diện.
        _database_script = database_script;
        Text = title;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1180, 760);
        MinimumSize = new Size(960, 640);
        AutoScaleMode = AutoScaleMode.Font;
        Font = new Font("Segoe UI", 10);

        ConfigureLayoutRows();
        ConfigureToolbar();
        ConfigureEditor();
        ConfigureGrid();
        AttachLayout();
        Shown += async (_, _) => await RunAsync(ReloadAsync);
    }

    // TƯ DUY: Đặt chiều cao của từng phần trong bố cục form quản lý.
    private void ConfigureLayoutRows()
    {
        // Bước 1: Chừa hàng riêng cho bộ lọc mở rộng, trình nhập và dòng trạng thái.
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 300));
        _layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
    }

    // TƯ DUY: Cài đặt tìm nhanh và các nút thao tác chung cho form quản lý.
    private void ConfigureToolbar()
    {
        // Bước 1: Lọc lại khi người dùng nhập từ khóa và bỏ thao tác khi đang tải.
        _toolbar.Dock = DockStyle.Fill;
        _toolbar.Padding = new Padding(8);
        _toolbar.WrapContents = false;
        SearchBox.Width = 240;
        SearchBox.PlaceholderText = "Tìm mã, tên, trạng thái...";
        SearchBox.TextChanged += (_, _) =>
        {
            if (!_isLoading)
            {
                ApplySearch();
                StartNewRecord();
                _messageLabel.Text = $"Đang hiển thị {Grid.Rows.Count} bản ghi.";
            }
        };
        _toolbar.Controls.Add(SearchBox);
        AddButton("Tải lại", async () => await ReloadAsync());
        AddButton("Thêm mới", () => { StartNewRecord(); return Task.CompletedTask; });
        AddButton("Lưu", SaveCurrentRecordAsync);
        AddButton("Xóa", DeleteCurrentRecordAsync);
        _recordLabel.AutoSize = true;
        _recordLabel.Margin = new Padding(12, 5, 0, 0);
        _toolbar.Controls.Add(_recordLabel);
    }

    // TƯ DUY: Thiết lập bố cục vùng nhập dữ liệu của các form quản lý.
    private void ConfigureEditor()
    {
        // Bước 1: Chia thành cặp cột nhãn và ô nhập, cho phép cuộn khi cần.
        _editor.Dock = DockStyle.Fill;
        _editor.AutoScroll = true;
        _editor.ColumnCount = 4;
        _editor.Padding = new Padding(8);
        _editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        _editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        _editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
    }

    // TƯ DUY: Cài đặt bảng kết quả và cách chọn hồ sơ để chỉnh sửa.
    private void ConfigureGrid()
    {
        // Bước 1: Chỉ lấy dữ liệu từ dòng được chọn khi quá trình nạp đã xong.
        Grid.Dock = DockStyle.Fill;
        Grid.ReadOnly = true;
        Grid.AllowUserToAddRows = false;
        Grid.AllowUserToDeleteRows = false;
        Grid.MultiSelect = false;
        Grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        Grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;
        Grid.AutoGenerateColumns = false;
        Grid.RowHeadersVisible = false;
        Grid.BackgroundColor = SystemColors.Window;
        Grid.SelectionChanged += (_, _) =>
        {
            if (_isLoading) return;
            if (Grid.CurrentRow?.DataBoundItem == null) return;
            FillInputs();
            _recordLabel.Text = $"Đang sửa mã {SelectedId}";
        };
    }

    // TƯ DUY: Gắn các phần đã chuẩn bị lên form theo thứ tự các hàng.
    private void AttachLayout()
    {
        // Bước 1: Đặt thanh công cụ, vùng nhập, bảng và thông báo vào đúng vị trí.
        _messageLabel.Dock = DockStyle.Fill;
        _messageLabel.Padding = new Padding(8, 4, 0, 0);
        _layout.Controls.Add(_toolbar, 0, 0);
        _layout.Controls.Add(ExtraToolbarPanel, 0, 1);
        _layout.Controls.Add(_editor, 0, 2);
        _layout.Controls.Add(Grid, 0, 3);
        _layout.Controls.Add(_messageLabel, 0, 4);
        Controls.Add(_layout);
    }

    // TƯ DUY: Lưu bản ghi hiện tại, giữ Id mới và tải lại danh sách.
    private async Task SaveCurrentRecordAsync()
    {
        // Bước 1: Giữ Id trước khi tải lại vì bước tải cũng có thể báo lỗi.
        int id = await SaveRecordAsync();
        // Nếu tải lại bị lỗi, lần lưu sau vẫn cập nhật đúng bản ghi vừa tạo.
        SelectedId = id;
        await ReloadAsync();
        _messageLabel.Text = $"Đã lưu bản ghi mã {id}.";
    }

    // TƯ DUY: Xác nhận và xóa bản ghi đang chọn rồi tải lại danh sách.
    private async Task DeleteCurrentRecordAsync()
    {
        // Bước 1: Chỉ xóa sau khi có bản ghi được chọn và người dùng đồng ý.
        if (SelectedId <= 0)
            throw new ArgumentException("Vui lòng chọn bản ghi cần xóa.");
        if (MessageBox.Show(this, "Xóa bản ghi đang chọn?", "Xác nhận xóa",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        await DeleteRecordAsync();
        await ReloadAsync();
        _messageLabel.Text = "Đã xóa bản ghi.";
    }

    // TƯ DUY: Nhận chiều cao và chỉnh phần thanh công cụ mở rộng.
    protected void SetExtraToolbarHeight(int height)
    {
        // Bước 1: Chỉ hiển thị vùng mở rộng khi có chiều cao dương.
        ExtraToolbarPanel.Visible = height > 0;
        _layout.RowStyles[1] = new RowStyle(SizeType.Absolute, Math.Max(0, height));
    }

    // TƯ DUY: Nhận nội dung và đưa vào dòng trạng thái của form.
    protected void SetStatusMessage(string message)
    {
        // Bước 1: Ghi nhãn trạng thái để người dùng thấy kết quả thao tác.
        _messageLabel.Text = message;
    }

    // TƯ DUY: Nhận nội dung cùng thao tác và thêm nút vào giao diện.
    protected void AddButton(string text, Func<Task> action)
    {
        // Bước 1: Gắn sự kiện để thao tác chạy khi người dùng bấm.
        var button = new Button { Text = text, AutoSize = true };
        button.Click += async (_, _) => await RunAsync(action);
        _toolbar.Controls.Add(button);
    }

    // TƯ DUY: Nhận tác vụ của form và chạy cùng cơ chế báo lỗi.
    private async Task RunAsync(Func<Task> action)
    {
        // Bước 1: Thực thi tác vụ và chuyển lỗi thành phản hồi cho người dùng.
        _toolbar.Enabled = false;
        _editor.Enabled = false;
        Grid.Enabled = false;
        UseWaitCursor = true;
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
            MessageBox.Show(this, $"Không thể truy cập dữ liệu. Kiểm tra SQL Server, biến HRM_CONNECTION_STRING và script {_database_script}.",
                "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _toolbar.Enabled = true;
            _editor.Enabled = true;
            Grid.Enabled = true;
            UseWaitCursor = false;
        }
    }

    // TƯ DUY: Tải lại dữ liệu nguồn để cập nhật màn hình bản ghi.
    private async Task ReloadAsync()
    {
        // Bước 1: Lấy dữ liệu theo yêu cầu hiện tại trước khi hiển thị và khôi phục lựa chọn.
        _isLoading = true;
        try
        {
            await LoadRecordsAsync();
            ApplySearch();
            StartNewRecord();
            _messageLabel.Text = $"Đang hiển thị {Grid.Rows.Count} bản ghi.";
        }
        finally
        {
            _isLoading = false;
        }
    }

    // TƯ DUY: Đặt lại vùng nhập để chuẩn bị cho một bản ghi mới.
    protected void StartNewRecord()
    {
        // Bước 1: Xóa lựa chọn cũ và phục hồi các giá trị mặc định.
        SelectedId = 0;
        Grid.ClearSelection();
        Grid.CurrentCell = null;
        ClearInputs();
        _recordLabel.Text = "Đang thêm mới";
    }

    // TƯ DUY: Khởi tạo hoặc gắn thành phần trình bày theo thông tin đã truyền.
    protected void AddField(string label, Control input)
    {
        // Bước 1: Thiết lập thứ tự, định dạng và vị trí để các trường hiển thị nhất quán.
        int index = _editor.Controls.Count / 2;
        int row = index / 2;
        int column = (index % 2) * 2;
        if (row >= _editor.RowCount)
        {
            _editor.RowCount = row + 1;
            _editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        }
        _editor.Controls.Add(new Label
        {
            Text = label, AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Left,
            Margin = new Padding(3, 10, 3, 0)
        }, column, row);
        input.Dock = DockStyle.Fill;
        input.Margin = new Padding(3, 6, 12, 6);
        _editor.Controls.Add(input, column + 1, row);
    }

    /// <summary>Đặt ô nhập liệu kèm nút "..." ngay bên cạnh để mở form tra cứu.</summary>
    // TƯ DUY: Khởi tạo hoặc gắn thành phần trình bày theo thông tin đã truyền.
    protected void AddFieldWithLookup(string label, Control input, EventHandler on_lookup_click)
    {
        // Bước 1: Thiết lập thứ tự, định dạng và vị trí để các trường hiển thị nhất quán.
        var container = new TableLayoutPanel
        {
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        container.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        container.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 36));
        container.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        input.Dock = DockStyle.Fill;
        input.Margin = Padding.Empty;
        var lookup_button = new Button
        {
            Text = "...",
            Dock = DockStyle.Fill,
            Margin = new Padding(4, 0, 0, 0)
        };
        lookup_button.Click += on_lookup_click;

        container.Controls.Add(input, 0, 0);
        container.Controls.Add(lookup_button, 1, 0);
        AddField(label, container);
    }

    // TƯ DUY: Khởi tạo hoặc gắn thành phần trình bày theo thông tin đã truyền.
    protected void AddColumn(string property, string header, string? format = null)
    {
        // Bước 1: Thiết lập thứ tự, định dạng và vị trí để các trường hiển thị nhất quán.
        var column = new DataGridViewTextBoxColumn { DataPropertyName = property, HeaderText = header };
        if (format != null) column.DefaultCellStyle.Format = format;
        Grid.Columns.Add(column);
    }

    // TƯ DUY: Nhận các tùy chọn và trả về control đã cấu hình.
    protected static ComboBox ChoiceBox()
    {
        // Bước 1: Đặt thuộc tính hiển thị và giới hạn nhập phù hợp với loại dữ liệu.
        return new() { DropDownStyle = ComboBoxStyle.DropDownList };
    }
    // TƯ DUY: Nhận các tùy chọn và trả về control đã cấu hình.
    protected static DateTimePicker DateBox(bool optional = false)
    {
        // Bước 1: Đặt thuộc tính hiển thị và giới hạn nhập phù hợp với loại dữ liệu.
        return new()
    {
        Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", ShowCheckBox = optional
    };
    }
    // TƯ DUY: Nhận các tùy chọn và trả về control đã cấu hình.
    protected static NumericUpDown NumberBox(decimal maximum)
    {
        // Bước 1: Đặt thuộc tính hiển thị và giới hạn nhập phù hợp với loại dữ liệu.
        return new()
    {
        Minimum = 0, Maximum = maximum, DecimalPlaces = 2, ThousandsSeparator = true
    };
    }

    // TƯ DUY: Nhận danh sách và cập nhật nguồn của bảng hoặc ô chọn.
    protected static void BindChoices(ComboBox box, List<LookupDto> choices)
    {
        // Bước 1: Giữ Id đi cùng nội dung hiển thị để chọn đúng bản ghi.
        box.DisplayMember = nameof(LookupDto.Name);
        box.ValueMember = nameof(LookupDto.Id);
        box.DataSource = choices;
        box.SelectedIndex = -1;
    }

    // TƯ DUY: Đọc lựa chọn hiện tại và trả về Id hoặc ngày tương ứng.
    protected static int ChoiceId(ComboBox box)
    {
        // Bước 1: Xét trạng thái chưa chọn để dùng giá trị dự phòng đúng quy ước.
        return box.SelectedValue is int id ? id : 0;
    }
    // TƯ DUY: Đọc lựa chọn hiện tại và trả về Id hoặc ngày tương ứng.
    protected static DateTime? OptionalDate(DateTimePicker box)
    {
        // Bước 1: Xét trạng thái chưa chọn để dùng giá trị dự phòng đúng quy ước.
        return box.Checked ? box.Value.Date : null;
    }

    // TƯ DUY: Nhận giá trị cần hiển thị và cập nhật control lựa chọn.
    protected static void SetDate(DateTimePicker box, DateTime? value)
    {
        // Bước 1: Bảo đảm giá trị có thể hiển thị, kể cả dữ liệu cũ không có sẵn trong danh sách.
        box.Value = value ?? DateTime.Today;
        if (box.ShowCheckBox) box.Checked = value.HasValue;
    }

    // TƯ DUY: Tải lại dữ liệu nguồn để cập nhật màn hình bản ghi.
    protected abstract Task LoadRecordsAsync();
    // TƯ DUY: Cập nhật bộ lọc hoặc hiển thị danh sách theo bộ lọc hiện tại.
    protected abstract void ApplySearch();
    // TƯ DUY: Chuyển dữ liệu của dòng đã chọn vào vùng nhập hoặc danh sách liên quan.
    protected abstract void FillInputs();
    // TƯ DUY: Đặt lại vùng nhập để chuẩn bị cho một bản ghi mới.
    protected abstract void ClearInputs();
    // TƯ DUY: Nhận dữ liệu hiện tại và trả về kết quả lưu bản ghi.
    protected abstract Task<int> SaveRecordAsync();
    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa bản ghi.
    protected abstract Task DeleteRecordAsync();
}
