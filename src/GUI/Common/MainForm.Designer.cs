

namespace GUI.Common;

// Tạo trang chính, menu điều hướng và vùng chứa form cho Program.cs.
partial class MainForm
{
    // TƯ DUY: Thiết lập tên và kích thước cơ bản của MainForm.
    private void InitializeComponent()
    {
        // Bước 1: Áp dụng cấu hình cửa sổ trước khi tạo các phần giao diện.
        SuspendLayout();
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1120, 640);
        MinimumSize = new Size(900, 560);
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Hệ thống quản lý nhân sự";
        ResumeLayout(false);
    }
}
