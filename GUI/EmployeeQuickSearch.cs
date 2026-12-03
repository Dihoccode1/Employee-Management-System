using BUS;
using DAO;

namespace GUI;

// Gợi ý ngay dưới ô nhập, hỗ trợ cả chuột và phím; không truy vấn SQL khi gõ.
internal sealed class EmployeeQuickSearch : IDisposable
{
    private readonly TextBox _input;
    private readonly ListBox _suggestions = new()
    {
        Name = "EmployeeQuickSearchSuggestions", BorderStyle = BorderStyle.None,
        IntegralHeight = false, DisplayMember = nameof(LookupItem.Name), TabStop = false
    };
    private readonly SuggestionPopup _popup = new();
    private Form? _owner_form;
    private List<LookupItem> _employees = [];
    private bool _committing, _disposed;

    public string SelectedEmployeeId => _employees.FirstOrDefault(item =>
        string.Equals(item.Name, _input.Text.Trim(), StringComparison.OrdinalIgnoreCase))?.Id ?? "";

    public EmployeeQuickSearch(TextBox input)
    {
        _input = input;
        input.Name = "EmployeeQuickSearchInput";
        input.PlaceholderText = "Nhập mã hoặc tên nhân viên; chọn gợi ý bên dưới...";
        _suggestions.Font = input.Font;
        _suggestions.Dock = DockStyle.Fill;
        _popup.Controls.Add(_suggestions);
        input.TextChanged += OnTextChanged;
        input.Enter += OnTextChanged;
        input.Leave += OnInputLeave;
        input.KeyDown += OnKeyDown;
        input.EnabledChanged += OnAvailabilityChanged;
        input.VisibleChanged += OnAvailabilityChanged;
        input.Disposed += OnInputDisposed;
        _suggestions.MouseClick += OnSuggestionClicked;
    }

    public void SetEmployees(List<LookupItem> employees)
    {
        _popup.Hide();
        _employees = employees;
    }

    private void OnTextChanged(object? sender, EventArgs args)
    {
        if (_committing || !_input.Focused || _input.Text.Trim().Length == 0 || SelectedEmployeeId.Length > 0)
        {
            _popup.Hide();
            return;
        }
        var matches = EmployeeQuickSearchBUS.Suggest(_employees, _input.Text);
        if (matches.Count == 0) { _popup.Hide(); return; }
        // Cập nhật gợi ý ngay trên TextChanged, không chờ Enter hay tải lại từ SQL.
        _suggestions.BeginUpdate();
        try
        {
            _suggestions.Items.Clear();
            _suggestions.Items.AddRange(matches.Cast<object>().ToArray());
            // Chưa chọn gợi ý khi chỉ đang gõ: Enter phải giữ nguyên từ khóa.
            _suggestions.SelectedIndex = -1;
        }
        finally { _suggestions.EndUpdate(); }
        int width = Math.Max(240, Math.Min(_input.Width, 640));
        int height = Math.Min(8, matches.Count) * _suggestions.ItemHeight + 6;
        _popup.ClientSize = new Size(width, height);
        var screen = Screen.FromControl(_input).WorkingArea;
        Point location = _input.PointToScreen(new Point(0, _input.Height));
        if (location.Y + _popup.Height > screen.Bottom)
            location.Y = _input.PointToScreen(Point.Empty).Y - _popup.Height;
        location.X = Math.Clamp(location.X, screen.Left, Math.Max(screen.Left, screen.Right - _popup.Width));
        _popup.Location = location;
        BindOwner();
        // Cửa sổ gợi ý không nhận focus: ký tự tiếp theo vẫn đi vào ô đang gõ.
        if (!_popup.Visible) _popup.Show(_owner_form);
    }

    private void OnKeyDown(object? sender, KeyEventArgs args)
    {
        if (args.KeyCode == Keys.Enter)
        {
            if (_popup.Visible && _suggestions.SelectedIndex >= 0) CommitSelection();
            else _popup.Hide();
            args.Handled = args.SuppressKeyPress = true;
            return;
        }
        if (!_popup.Visible && (args.KeyCode is Keys.Down or Keys.Up)) OnTextChanged(sender, EventArgs.Empty);
        if (!_popup.Visible) return;
        if (args.KeyCode is Keys.Down or Keys.Up)
        {
            int offset = args.KeyCode == Keys.Down ? 1 : -1;
            int selected_index = _suggestions.SelectedIndex;
            _suggestions.SelectedIndex = selected_index < 0
                ? (offset > 0 ? 0 : _suggestions.Items.Count - 1)
                : Math.Clamp(selected_index + offset, 0, _suggestions.Items.Count - 1);
        }
        else if (args.KeyCode == Keys.Escape) _popup.Hide();
        else return;
        args.Handled = args.SuppressKeyPress = true;
    }

    private void OnSuggestionClicked(object? sender, MouseEventArgs args)
    {
        int index = _suggestions.IndexFromPoint(args.Location);
        if (args.Button != MouseButtons.Left || index < 0) return;
        _suggestions.SelectedIndex = index;
        CommitSelection();
    }

    private void CommitSelection()
    {
        if (_suggestions.SelectedItem is not LookupItem employee) return;
        _committing = true;
        try
        {
            _popup.Hide();
            _input.Text = employee.Name;
            _input.Focus();
            _input.Select(_input.TextLength, 0);
        }
        finally { _committing = false; }
    }

    private void OnAvailabilityChanged(object? sender, EventArgs args)
    {
        if (!_input.Enabled || !_input.Visible) _popup.Hide();
    }

    private void BindOwner()
    {
        Form? owner = _input.TopLevelControl as Form ?? _input.FindForm();
        if (ReferenceEquals(owner, _owner_form)) return;
        UnbindOwner();
        _owner_form = owner;
        if (owner is null) return;
        owner.Deactivate += OnOwnerChanged;
        owner.LocationChanged += OnOwnerChanged;
        owner.SizeChanged += OnOwnerChanged;
    }

    private void OnOwnerChanged(object? sender, EventArgs args)
    {
        if (!_popup.ContainsFocus) _popup.Hide();
    }

    private void OnInputLeave(object? sender, EventArgs args)
    {
        // Chờ thao tác click vào danh sách hoàn tất trước khi kiểm tra focus.
        if (_disposed || !_input.IsHandleCreated) return;
        _input.BeginInvoke(() =>
        {
            if (!_disposed && !_input.Focused && !_popup.ContainsFocus) _popup.Hide();
        });
    }

    private void UnbindOwner()
    {
        if (_owner_form is null) return;
        _owner_form.Deactivate -= OnOwnerChanged;
        _owner_form.LocationChanged -= OnOwnerChanged;
        _owner_form.SizeChanged -= OnOwnerChanged;
        _owner_form = null;
    }

    private void OnInputDisposed(object? sender, EventArgs args) => Dispose();

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _input.TextChanged -= OnTextChanged;
        _input.Enter -= OnTextChanged;
        _input.Leave -= OnInputLeave;
        _input.KeyDown -= OnKeyDown;
        _input.EnabledChanged -= OnAvailabilityChanged;
        _input.VisibleChanged -= OnAvailabilityChanged;
        _input.Disposed -= OnInputDisposed;
        _suggestions.MouseClick -= OnSuggestionClicked;
        UnbindOwner();
        _popup.Dispose();
    }

    private sealed class SuggestionPopup : Form
    {
        public SuggestionPopup()
        {
            FormBorderStyle = FormBorderStyle.FixedSingle;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            MinimizeBox = MaximizeBox = ControlBox = false;
            AutoScaleMode = AutoScaleMode.None;
        }

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                var parameters = base.CreateParams;
                // Không kích hoạt popup khi mở; cửa sổ phụ không xuất hiện trên thanh tác vụ.
                parameters.ExStyle |= 0x08000000 | 0x00000080; // WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW.
                return parameters;
            }
        }
    }
}
