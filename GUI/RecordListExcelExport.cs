using BUS;

namespace GUI;

internal static class RecordListExcelExport
{
    public static void Save(Form owner, string title, string subtitle, string file_name,
        IReadOnlyList<string> columns, IReadOnlyList<object?[]> rows)
    {
        foreach (char invalid in Path.GetInvalidFileNameChars()) file_name = file_name.Replace(invalid, '_');
        using var dialog = new SaveFileDialog
        {
            Title = "Xuất Excel - " + title, Filter = "Excel (*.xls)|*.xls", DefaultExt = "xls",
            AddExtension = true, OverwritePrompt = true, CheckPathExists = true, FileName = file_name
        };
        if (dialog.ShowDialog(owner) != DialogResult.OK) return;
        try
        {
            new RecordListExcelBUS().ExportXls(dialog.FileName, title, subtitle, columns, rows);
            MessageBox.Show(owner, "Đã xuất Excel:\n" + dialog.FileName, "Xuất Excel", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception error)
        {
            MessageBox.Show(owner, "Không thể xuất Excel.\n" + error.Message, "Xuất Excel", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
