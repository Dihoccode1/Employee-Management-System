using System.ComponentModel.DataAnnotations;

namespace Web.MoHinh;

// Chỉ nhận những ô được phép nhập; các khoản lương tự tính luôn lấy từ BUS.
public sealed class DuLieuNhapBangLuong
{
    [Required(ErrorMessage = "Hãy chọn chấm công tháng."), StringLength(25)]
    [RegularExpression(@"^CCT[0-9]+$", ErrorMessage = "Mã chấm công tháng không hợp lệ.")]
    public string MaChamCongThang { get; set; } = string.Empty;

    [Range(typeof(decimal), "0", "9999999999999999.99", ErrorMessage = "Phụ cấp chức vụ phải là số tiền không âm hợp lệ.")]
    public decimal PhuCapChucVu { get; set; }

    [Range(typeof(decimal), "0", "9999999999999999.99", ErrorMessage = "Tiền phạt phải là số tiền không âm hợp lệ.")]
    public decimal TienPhat { get; set; }
    [StringLength(25), RegularExpression(@"^QDP[0-9]+$")]
    public string? MaQuyDinhPhat { get; set; }
    [StringLength(500)]
    public string LyDoPhat { get; set; } = "";
    [StringLength(500)]
    public string LyDoPhuCapChucVu { get; set; } = "";

    [Required(ErrorMessage = "Hãy nhập trạng thái."), StringLength(50, ErrorMessage = "Trạng thái tối đa 50 ký tự.")]
    public string TrangThai { get; set; } = "Chờ chi trả";
}

// Dữ liệu tìm kiếm trên URL; GET cho phép tải lại hoặc gửi liên kết có bộ lọc.
public sealed class BoLocTrangBangLuong
{
    [StringLength(200, ErrorMessage = "Từ khóa tối đa 200 ký tự.")]
    public string? TuKhoa { get; set; }
    public bool DungDieuKienSo { get; set; }
    public string Ghep { get; set; } = "and";
    public string SoSanh { get; set; } = "eq";

    [Range(typeof(decimal), "0", "9999999999999999.99", ErrorMessage = "Mức lương lọc phải là số tiền không âm hợp lệ.")]
    public decimal? SoTien { get; set; }
    public bool PhuDinh { get; set; }
}
