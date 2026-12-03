using BUS;

namespace GUI;
// Khởi tạo WinForms từ cấu hình kết nối và mở ManHinhChinh.cs.
internal static class ChuongTrinh
{
    // TƯ DUY: Đọc cấu hình để khởi động ứng dụng WinForms.
    [STAThread]
    private static void Main()
    {
        // Bước 1: Khởi tạo WinForms và chỉ mở cửa sổ khi có chuỗi kết nối.
        ApplicationConfiguration.Initialize();
        var chuoi_ket_noi = Environment.GetEnvironmentVariable("HRM_CONNECTION_STRING");
        if (string.IsNullOrWhiteSpace(chuoi_ket_noi))
        {
            MessageBox.Show("Vui lòng cấu hình HRM_CONNECTION_STRING theo README.", "Cấu hình SQL Server");
            return;
        }
        Application.Run(new ManHinhChinh(BoTaoDichVu.TaoNhanVienDichVu(chuoi_ket_noi), chuoi_ket_noi));
    }
}
