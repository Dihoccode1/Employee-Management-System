using System.Globalization;
using BUS;

namespace GUI;

// Lấy đúng các dòng/cột đang hiển thị, không truy vấn lại toàn bộ dữ liệu sau khi lọc.
internal static class SearchResultsExcelExport
{
    internal sealed record TableData(string[] Columns, object?[][] Rows);

    public static Button CreateButton(Control table, Func<string> title, string caption = "Xuất Excel",
        IReadOnlyDictionary<int, string>? value_properties = null)
    {
        var button = new Button
        {
            Name = "ExportSearchResultsExcel", Text = caption, AutoSize = true,
            MinimumSize = new Size(90, 30), Margin = new Padding(3), Tag = table
        };
        void Update() => button.Enabled = table.Enabled && !table.IsDisposed;
        table.EnabledChanged += (_, _) => Update();
        button.Click += (_, _) => Save(table, title(), value_properties);
        Update();
        return button;
    }

    internal static TableData ReadTable(Control table, IReadOnlyDictionary<int, string>? value_properties = null)
    {
        object? ExcelValue(object? value, string? format = null) => value switch
        {
            null or DBNull => null,
            DateTime date => date.ToString(string.IsNullOrEmpty(format) ? "dd/MM/yyyy" : format, CultureInfo.CurrentCulture),
            _ => value
        };
        if (table is DataGridView grid)
        {
            var columns = grid.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).OrderBy(c => c.DisplayIndex).ToArray();
            var rows = grid.Rows.Cast<DataGridViewRow>().Where(r => !r.IsNewRow && r.Visible)
                .Select(r => columns.Select(c => ExcelValue(r.Cells[c.Index].Value, r.Cells[c.Index].InheritedStyle.Format)).ToArray()).ToArray();
            return new(columns.Select(c => c.HeaderText).ToArray(), rows);
        }
        if (table is ListView list)
        {
            var columns = list.Columns.Cast<ColumnHeader>().Where(c => c.Width > 0).OrderBy(c => c.DisplayIndex).ToArray();
            var rows = list.Items.Cast<ListViewItem>().Select(item => columns.Select(column =>
            {
                if (value_properties is not null && value_properties.TryGetValue(column.Index, out string? property) && item.Tag is not null)
                    return ExcelValue(item.Tag.GetType().GetProperty(property)!.GetValue(item.Tag));
                return column.Index < item.SubItems.Count ? item.SubItems[column.Index].Text : (object?)null;
            }).ToArray()).ToArray();
            return new(columns.Select(c => c.Text).ToArray(), rows);
        }
        throw new ArgumentException("Bảng này chưa hỗ trợ xuất Excel.");
    }

    private static void Save(Control table, string title, IReadOnlyDictionary<int, string>? value_properties)
    {
        if (!table.Enabled || table.IsDisposed) return;
        var owner = table.FindForm();
        try
        {
            var data = ReadTable(table, value_properties);
            string file_name = title;
            foreach (char invalid in Path.GetInvalidFileNameChars()) file_name = file_name.Replace(invalid, '_');
            using var dialog = new SaveFileDialog
            {
                Title = "Xuất Excel - " + title, Filter = "Excel (*.xlsx)|*.xlsx", DefaultExt = "xlsx",
                AddExtension = true, OverwritePrompt = true, CheckPathExists = true,
                FileName = $"{file_name}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
            };
            if (dialog.ShowDialog(owner) != DialogResult.OK) return;
            string scope = table.Parent is GroupBox group ? group.Text : "Kết quả đang hiển thị";
            new RecordListExcelBUS().ExportXlsx(dialog.FileName, title, scope, data.Columns, data.Rows);
            MessageBox.Show(owner, $"Đã xuất {data.Rows.Length} bản ghi:\n{dialog.FileName}", "Xuất Excel", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception error)
        {
            MessageBox.Show(owner, "Không thể xuất Excel.\n" + error.Message, "Xuất Excel", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
