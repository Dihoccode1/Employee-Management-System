using System.Globalization;

namespace GUI;

// Các form chỉ khai báo ô lọc; sự kiện tìm kiếm được chuyển cho BUS qua form.
public sealed class AdvancedSearchPanel : TableLayoutPanel
{
    private readonly TableLayoutPanel _fields = new() { Dock = DockStyle.Fill, ColumnCount = 4, Margin = Padding.Empty };
    private readonly ComboBox _match_box = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 245 };
    private readonly CheckBox _exclude_box = new() { Text = "Loại trừ kết quả khớp", AutoSize = true, Margin = new Padding(8, 7, 12, 0) };
    private readonly List<Control> _inputs = new();
    private readonly Label _hint_label = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string HintText { get => _hint_label.Text; set => _hint_label.Text = value; }
    public bool MatchAny => _match_box.SelectedIndex == 1;
    public bool ExcludeMatches => _exclude_box.Checked;
    public int PanelHeight => _fields.RowCount * 36 + 74;
    public event EventHandler? SearchRequested;
    public event EventHandler? ClearRequested;

    public AdvancedSearchPanel(string hint = "Bỏ trống mục không cần lọc; tích chọn ngày nếu cần.")
    {
        Dock = DockStyle.Fill;
        Margin = Padding.Empty;
        ColumnCount = 1;
        RowCount = 3;
        Padding = new Padding(4);
        RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        _hint_label.Text = hint;
        Controls.Add(_hint_label, 0, 0);
        _fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        _fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        _fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        Controls.Add(_fields, 0, 1);
        _match_box.Items.AddRange(["Khớp tất cả thông tin", "Khớp ít nhất một thông tin"]);
        _match_box.SelectedIndex = 0;
        _match_box.Margin = new Padding(3, 5, 3, 3);
        var find = new Button { Text = "Tìm kiếm", AutoSize = true, MinimumSize = new Size(80, 30), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(22, 128, 96), ForeColor = Color.White };
        find.FlatAppearance.BorderSize = 0;
        var clear = new Button { Text = "Xóa bộ lọc", AutoSize = true, MinimumSize = new Size(80, 30) };
        find.Click += (_, _) => SearchRequested?.Invoke(this, EventArgs.Empty);
        clear.Click += (_, _) => ClearRequested?.Invoke(this, EventArgs.Empty);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty };
        actions.Controls.AddRange([_match_box, _exclude_box, find, clear]);
        Controls.Add(actions, 0, 2);
    }

    public void AddField(string label, Control input)
    {
        int index = _inputs.Count, row = index / 2, column = (index % 2) * 2;
        if (row >= _fields.RowCount)
        {
            _fields.RowCount = row + 1;
            _fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        }
        _fields.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, column, row);
        input.Dock = DockStyle.Fill;
        input.Margin = new Padding(3, 4, 8, 3);
        _fields.Controls.Add(input, column + 1, row);
        _inputs.Add(input);
        input.KeyDown += (_, args) =>
        {
            if (args.KeyCode != Keys.Enter) return;
            args.SuppressKeyPress = true;
            SearchRequested?.Invoke(this, EventArgs.Empty);
        };
    }

    public void ClearInputs()
    {
        foreach (Control input in _inputs)
            switch (input)
            {
                case TextBox text: text.Clear(); break;
                case ComboBox choice: choice.SelectedIndex = choice.Items.Count > 0 ? 0 : -1; break;
                case DateTimePicker date: date.Checked = false; break;
            }
        _match_box.SelectedIndex = 0;
        _exclude_box.Checked = false;
    }

    public static decimal? ReadNumber(TextBox input, string label)
    {
        if (string.IsNullOrWhiteSpace(input.Text)) return null;
        if (decimal.TryParse(input.Text.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out decimal value)
            || decimal.TryParse(input.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out value)) return value;
        input.Focus();
        throw new ArgumentException($"{label} phải là số hợp lệ.");
    }
}
