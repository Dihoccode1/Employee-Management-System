using DAO;

namespace BUS;

// GUI cung cấp nội dung đang xem; BUS xuất PDF Unicode, không đọc lại hoặc cập nhật DB.
public sealed class RecordDetailsPdfBUS
{
    public void ExportPdf(string file_path, RecordDetailsReport report)
    {
        if (string.IsNullOrWhiteSpace(file_path)) throw new ArgumentException("Hãy chọn đường dẫn lưu PDF.");
        ArgumentNullException.ThrowIfNull(report);
        if (string.IsNullOrWhiteSpace(report.Title) || report.Sections.Count == 0)
            throw new ArgumentException("Chưa có thông tin chi tiết để xuất PDF.");
        new ProjectPdfReportBUS().ExportRecordDetailsToPdf(file_path, report);
    }
}
