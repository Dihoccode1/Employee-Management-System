using BUS;
using BUS.Common;

namespace GUI.Common;
// Khởi tạo WinForms từ cấu hình kết nối và mở MainForm.cs.
internal static class Program
{
    // TƯ DUY: Đọc cấu hình để khởi động ứng dụng WinForms.
    [STAThread]
    private static void Main()
    {
        // Bước 1: Khởi tạo WinForms và chỉ mở cửa sổ khi có chuỗi kết nối.
        ApplicationConfiguration.Initialize();
        var connectionString = Environment.GetEnvironmentVariable("HRM_CONNECTION_STRING");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            MessageBox.Show("Vui lòng cấu hình HRM_CONNECTION_STRING theo README.", "Cấu hình SQL Server");
            return;
        }
        Application.Run(new MainForm(ServiceFactory.CreateEmployeeService(connectionString), connectionString));
    }
}
