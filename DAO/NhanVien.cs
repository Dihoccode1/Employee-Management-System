using System;

namespace DAO;

/// <summary>Hồ sơ nhân viên dùng một mã Ma duy nhất cho khóa chính và liên kết FK cùng các thuộc tính ERD.</summary>
public sealed class NhanVien
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    public string Ma { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("lastName")]
    public string Ho { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("firstName")]
    public string TenRieng { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("fullName")]
    public string HoTen { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("dateOfBirth")]
    public DateTime NgaySinh { get; set; } = new DateTime(2000, 1, 1);
    [System.Text.Json.Serialization.JsonPropertyName("gender")]
    public string GioiTinh { get; set; } = "Nam";
    [System.Text.Json.Serialization.JsonPropertyName("phoneNumber")]
    public string SoDienThoai { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("email")]
    public string? Email { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("departmentId")]
    public string? MaPhongBan { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("departmentName")]
    public string TenPhongBan { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("positionId")]
    public string? MaChucVu { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("positionName")]
    public string TenChucVu { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("hireDate")]
    public DateTime NgayVaoLam { get; set; } = DateTime.Today;
    [System.Text.Json.Serialization.JsonPropertyName("status")]
    public string TrangThai { get; set; } = "Đang làm việc";
    [System.Text.Json.Serialization.JsonPropertyName("isActive")]
    public bool DangHoatDong { get; set; } = true;
    [System.Text.Json.Serialization.JsonPropertyName("currentBaseSalary")]
    public decimal LuongCoBanHienHanh { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("degree")]
    public string? BangCap { get; set; }

    /// <summary>Đồng bộ qua lại giữa Họ/Tên (theo ERD) và Họ tên đầy đủ (dùng cho Dự án/Chấm công).</summary>
    public void DongBoHoTen()
    {
        Ho = Ho?.Trim() ?? string.Empty;
        TenRieng = TenRieng?.Trim() ?? string.Empty;
        HoTen = HoTen?.Trim() ?? string.Empty;

        // Nếu người dùng nhập Họ + Tên thì tự ghép HoTen tương ứng.
        if (!string.IsNullOrEmpty(Ho) || !string.IsNullOrEmpty(TenRieng))
        {
            HoTen = string.Join(" ", new[] { Ho, TenRieng }
                .Where(phan => !string.IsNullOrWhiteSpace(phan)));
            return;
        }

        // Ngược lại, nếu chỉ truyền HoTen (từ API/chuc_nang khác) thì tách thành Họ và Tên.
        if (!string.IsNullOrEmpty(HoTen))
        {
            int cuoi_khoang_trang = HoTen.LastIndexOf(' ');
            if (cuoi_khoang_trang > 0)
            {
                Ho = HoTen[..cuoi_khoang_trang].Trim();
                TenRieng = HoTen[(cuoi_khoang_trang + 1)..].Trim();
            }
            else
            {
                Ho = string.Empty;
                TenRieng = HoTen;
            }
        }
    }
}
