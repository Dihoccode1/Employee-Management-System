using System.Globalization;
using System.Text.RegularExpressions;

namespace GUI;

// Các màn hình chỉ khai báo ô lọc; sự kiện tìm kiếm được chuyển cho BUS qua màn hình.
public sealed class AdvancedSearchPanel : TableLayoutPanel
{
    private readonly TableLayoutPanel _fields = new() { Dock = DockStyle.Fill, ColumnCount = 4, Margin = Padding.Empty };
    private readonly ComboBox _match_box = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 245 };
    private readonly CheckBox _exclude_box = new() { Text = "Loại trừ kết quả khớp", AutoSize = true, Margin = new Padding(8, 7, 12, 0) };
    private readonly List<Control> _inputs = new();
    private readonly Label _hint_label = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Action search_from_keyboard;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string HintText { get => _hint_label.Text; set => _hint_label.Text = value; }
    public bool MatchAny => _match_box.SelectedIndex == 1;
    public bool ExcludeMatches => _exclude_box.Checked;
    public int PanelHeight => _fields.RowCount * 36 + 74;
    public event EventHandler? SearchRequested;
    public event EventHandler? ClearRequested;

    public AdvancedSearchPanel(string suggestion = "Tìm kiếm nâng cao",ComboBox? matches=null,CheckBox? negate=null,Button? search_button=null,Button? clear_button=null)
    {
        if(matches is not null)_match_box=matches;
        if(negate is not null)_exclude_box=negate;
        search_from_keyboard=()=>{if(search_button is not null)search_button.PerformClick();else SearchRequested?.Invoke(this,EventArgs.Empty);};
        Dock = DockStyle.Fill;
        Margin = Padding.Empty;
        ColumnCount = 1;
        RowCount = 3;
        Padding = new Padding(4);
        RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        _hint_label.Text = suggestion;
        Controls.Add(_hint_label, 0, 0);
        _fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        _fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        _fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        Controls.Add(_fields, 0, 1);
        if(_match_box.Items.Count==0)_match_box.Items.AddRange(["Khớp tất cả thông tin", "Khớp ít nhất một thông tin"]);
        if(_match_box.SelectedIndex<0)_match_box.SelectedIndex = 0;
        _match_box.Margin = new Padding(3, 5, 3, 3);
        var find = search_button ?? new Button { Text = "Tìm kiếm", AutoSize = true, MinimumSize = new Size(80, 30) };
        find.FlatStyle=FlatStyle.Flat;find.BackColor=Color.FromArgb(22,128,96);find.ForeColor=Color.White;
        find.FlatAppearance.BorderSize = 0;
        var clear = clear_button ?? new Button { Text = "Xóa bộ lọc", AutoSize = true, MinimumSize = new Size(80, 30) };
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
        void BindEnterKey(Control o) => o.KeyDown += (_, args) =>
        {
            if (args.KeyCode != Keys.Enter) return;
            args.SuppressKeyPress = true;
            search_from_keyboard();
        };
        void Invoke(Control o)
        {
            BindEnterKey(o);
            foreach (Control child in o.Controls) Invoke(child);
        }
        Invoke(input);
    }

    public void ClearInputs()
    {
        void Delete(Control input)
        {
            switch (input)
            {
                case TextBox text: text.Clear(); break;
                case ComboBox choice: choice.SelectedIndex = choice.Items.Count > 0 ? 0 : -1; break;
                case DateTimePicker date: date.Checked = false; break;
                default: foreach (Control child in input.Controls) Delete(child); break;
            }
        }
        foreach (Control input in _inputs) Delete(input);
        _match_box.SelectedIndex = 0;
        _exclude_box.Checked = false;
    }

    public static decimal? ReadNumber(TextBox input, string label)
    {
        if (string.IsNullOrWhiteSpace(input.Text)) return null;
        string text_value=input.Text.Trim();
        var culture=text_value.Contains(',')||Regex.IsMatch(text_value,@"^-?\d{1,3}(\.\d{3})+$")?CultureInfo.GetCultureInfo("vi-VN"):CultureInfo.InvariantCulture;
        if (decimal.TryParse(text_value, NumberStyles.Number, culture, out decimal value)) return value;
        input.Focus();
        throw new ArgumentException($"{label} phải là số hợp lệ.");
    }

    public static Control AddField(Control from,Control to,string name="")
    {
        var panel=new TableLayoutPanel {ColumnCount=3,RowCount=1,Margin=Padding.Empty,Name=name};
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,24));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        from.Dock=to.Dock=DockStyle.Fill;from.Margin=to.Margin=Padding.Empty;
        panel.Controls.Add(from,0,0);panel.Controls.Add(new Label {Text="–",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter},1,0);panel.Controls.Add(to,2,0);
        return panel;
    }
}
