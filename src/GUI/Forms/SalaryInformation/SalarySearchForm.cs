using DTO.SalaryInformation;

namespace GUI.Forms.SalaryInformation;

// Cho phép chỉnh điều kiện số rồi trả lại bộ lọc cho SalaryFormBase.cs.
internal sealed class SalarySearchForm : Form
{
    private readonly CheckBox _use_amount = new() { Text = "Bật điều kiện số", AutoSize = true };
    private readonly ComboBox _join = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _comparison = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly NumericUpDown _amount = new()
    {
        DecimalPlaces = 2, ThousandsSeparator = true, Maximum = 9999999999999999.99m
    };
    private readonly CheckBox _negate = new() { Text = "NOT (phủ định kết quả)", AutoSize = true };
    private static readonly (string Label, SalarySearchOperator Value)[] Comparisons =
    [
        ("=", SalarySearchOperator.Equal), ("<>", SalarySearchOperator.NotEqual),
        (">", SalarySearchOperator.Greater), (">=", SalarySearchOperator.GreaterOrEqual),
        ("<", SalarySearchOperator.Less), ("<=", SalarySearchOperator.LessOrEqual)
    ];

    public SalarySearchFilter Filter { get; private set; }

    // TƯ DUY: Nhận bộ lọc cùng tên trường số để mở hộp thoại tìm kiếm.
    public SalarySearchForm(string amount_label, SalarySearchFilter filter)
    {
        // Bước 1: Đưa giá trị của bộ lọc hiện tại lên các control trước khi hiển thị.
        Filter = filter;
        Text = "Tìm kiếm nâng cao";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(440, 252);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        _use_amount.Checked = filter.Value.HasValue;
        _negate.Checked = filter.Negate;
        _join.Items.AddRange(["AND", "OR"]);
        _join.SelectedIndex = filter.Join == SalarySearchJoin.All ? 0 : 1;
        _comparison.Items.AddRange(Comparisons.Select(item => item.Label).Cast<object>().ToArray());
        _comparison.SelectedIndex = Math.Max(0, Array.FindIndex(Comparisons, item => item.Value == filter.Comparison));
        _amount.Value = filter.Value ?? 0;

        Controls.Add(BuildLayout(amount_label));
    }

    // TƯ DUY: Khởi tạo hoặc gắn thành phần trình bày theo thông tin đã truyền.
    private static void AddRow(TableLayoutPanel layout, int row, string title, Control input)
    {
        // Bước 1: Thiết lập thứ tự, định dạng và vị trí để các trường hiển thị nhất quán.
        layout.Controls.Add(new Label { Text = title, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        input.Dock = DockStyle.Fill;
        layout.Controls.Add(input, 1, row);
    }

    // TƯ DUY: Nhận tên trường số, trả về bố cục cửa sổ tìm kiếm.
    private TableLayoutPanel BuildLayout(string amount_label)
    {
        // Bước 1: Bố trí lựa chọn từ khóa, số tiền và nút xác nhận theo hàng.
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 6, Padding = new Padding(14) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        for (int row = 0; row < 6; row++)
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));

        layout.Controls.Add(_use_amount, 0, 0);
        AddRow(layout, 1, "Kết hợp với từ khóa", _join);
        AddRow(layout, 2, "Toán tử", _comparison);
        AddRow(layout, 3, amount_label, _amount);
        layout.Controls.Add(_negate, 0, 4);
        layout.SetColumnSpan(_negate, 2);
        AttachButtons(layout);
        return layout;
    }

    // TƯ DUY: Nhận bố cục và gắn nút dùng hoặc xóa bộ lọc.
    private void AttachButtons(TableLayoutPanel layout)
    {
        // Bước 1: Đăng ký sự kiện và giữ nút Áp dụng là nút xác nhận mặc định.
        var apply = new Button { Text = "Áp dụng", AutoSize = true };
        var reset = new Button { Text = "Bỏ bộ lọc", AutoSize = true };
        apply.Click += (_, _) =>
        {
            Filter = new("", _join.SelectedIndex == 0 ? SalarySearchJoin.All : SalarySearchJoin.Any,
                _negate.Checked, Comparisons[_comparison.SelectedIndex].Value,
                _use_amount.Checked ? _amount.Value : null);
            DialogResult = DialogResult.OK;
        };
        reset.Click += (_, _) =>
        {
            Filter = new("", SalarySearchJoin.All, false, SalarySearchOperator.Equal, null);
            DialogResult = DialogResult.OK;
        };
        layout.Controls.Add(reset, 0, 5);
        layout.Controls.Add(apply, 1, 5);
        AcceptButton = apply;
    }
}
