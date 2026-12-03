using DAO;

namespace GUI;

/// <summary>
/// Lưu trữ kết quả lựa chọn từ các form tra cứu thông qua biến static (lấy một lần rồi xóa để tránh dùng lại dữ liệu cũ).
/// </summary>
// Chuyển lựa chọn từ các màn hình tra cứu sang màn hình đã yêu cầu.
public static class KhoLuaChonTraCuu
{
    private static NhanVien? _da_chon_nhan_vien;
    private static PhongBan? _da_chon_phong_ban;
    private static ChucVu? _da_chon_chuc_vu;

    // TƯ DUY: Nhận mục đã chọn và lưu lại để màn hình gọi lấy kết quả.
    public static void DatNhanVien(NhanVien? nhan_vien)
    {
        // Bước 1: Ghi lựa chọn của lần tra cứu hiện tại.
        _da_chon_nhan_vien = nhan_vien;
    }

    // TƯ DUY: Trả về mục đã chọn để màn hình gọi tiếp tục xử lý.
    public static NhanVien? LayNhanVien()
    {
        // Bước 1: Lấy lựa chọn đã lưu rồi xóa nó để lần tra cứu sau bắt đầu sạch.
        NhanVien? muc = _da_chon_nhan_vien;
        _da_chon_nhan_vien = null;
        return muc;
    }

    // TƯ DUY: Nhận mục đã chọn và lưu lại để màn hình gọi lấy kết quả.
    public static void DatPhongBan(PhongBan? phong_ban)
    {
        // Bước 1: Ghi lựa chọn của lần tra cứu hiện tại.
        _da_chon_phong_ban = phong_ban;
    }

    // TƯ DUY: Trả về mục đã chọn để màn hình gọi tiếp tục xử lý.
    public static PhongBan? LayPhongBan()
    {
        // Bước 1: Lấy lựa chọn đã lưu rồi xóa nó để lần tra cứu sau bắt đầu sạch.
        PhongBan? muc = _da_chon_phong_ban;
        _da_chon_phong_ban = null;
        return muc;
    }

    // TƯ DUY: Nhận mục đã chọn và lưu lại để màn hình gọi lấy kết quả.
    public static void DatChucVu(ChucVu? chuc_vu)
    {
        // Bước 1: Ghi lựa chọn của lần tra cứu hiện tại.
        _da_chon_chuc_vu = chuc_vu;
    }

    // TƯ DUY: Trả về mục đã chọn để màn hình gọi tiếp tục xử lý.
    public static ChucVu? LayChucVu()
    {
        // Bước 1: Lấy lựa chọn đã lưu rồi xóa nó để lần tra cứu sau bắt đầu sạch.
        ChucVu? muc = _da_chon_chuc_vu;
        _da_chon_chuc_vu = null;
        return muc;
    }
}
