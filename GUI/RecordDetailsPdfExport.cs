using BUS;
using DAO;

namespace GUI;

internal static class RecordDetailsPdfExport
{
    public static void Save(Form owner, RecordDetailsReport report, string file_name)
    {
        foreach (char invalid in Path.GetInvalidFileNameChars()) file_name = file_name.Replace(invalid, '_');
        using var dialog = new SaveFileDialog
        {
            Title = "Xuất PDF - " + report.Title, Filter = "PDF (*.pdf)|*.pdf", DefaultExt = "pdf",
            AddExtension = true, OverwritePrompt = true, CheckPathExists = true, FileName = file_name
        };
        if (dialog.ShowDialog(owner) != DialogResult.OK) return;
        try
        {
            new RecordDetailsPdfBUS().ExportPdf(dialog.FileName, report);
            MessageBox.Show(owner, "Đã xuất PDF:\n" + dialog.FileName, "Xuất PDF", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception error)
        {
            MessageBox.Show(owner, "Không thể xuất PDF.\n" + error.Message, "Xuất PDF", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
