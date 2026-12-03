namespace BUS;

// Các kiểm tra chung; không tự tính tiền, tiến độ hoặc trạng thái.
internal static class KiemTraDuLieuDuAn
{
    public const decimal ToiDaTien = 9999999999999999.99m;

    public static string BatBuocVanBan(string? gia_tri, string nhan, int toi_da_do_dai)
    {
        string van_ban = (gia_tri ?? "").Trim();
        if (van_ban.Length == 0)
            throw new ArgumentException($"Vui lòng nhập {nhan}.");
        if (van_ban.Length > toi_da_do_dai)
            throw new ArgumentException($"{nhan} không được quá {toi_da_do_dai} ký tự.");
        return van_ban;
    }

    public static string TuyChonVanBan(string? gia_tri, string nhan, int toi_da_do_dai)
    {
        string van_ban = (gia_tri ?? "").Trim();
        if (van_ban.Length > toi_da_do_dai)
            throw new ArgumentException($"{nhan} không được quá {toi_da_do_dai} ký tự.");
        return van_ban;
    }

    public static void KiemTraMaBatBuoc(string id, string nhan)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException($"Vui lòng chọn {nhan}.");
    }

    public static void KiemTraMaBanGhi(string id)
    {
        if (id is null)
            throw new ArgumentException("Mã bản ghi không hợp lệ.");
    }

    public static void KiemTraSo(decimal gia_tri, string nhan, decimal toi_da)
    {
        if (gia_tri < 0 || gia_tri > toi_da)
            throw new ArgumentException($"{nhan} phải từ 0 đến {toi_da:N2}.");
        if (decimal.Round(gia_tri, 2) != gia_tri)
            throw new ArgumentException($"{nhan} chỉ được có tối đa 2 chữ số thập phân.");
    }

    public static void CacNgay(DateTime bat_dau_ngay, DateTime han_hoan_thanh, DateTime? hoan_thanh_ngay)
    {
        if (han_hoan_thanh.Date < bat_dau_ngay.Date)
            throw new ArgumentException("Hạn hoàn thành không được trước ngày bắt đầu.");
        if (hoan_thanh_ngay.HasValue && hoan_thanh_ngay.Value.Date < bat_dau_ngay.Date)
            throw new ArgumentException("Ngày hoàn thành không được trước ngày bắt đầu.");
        // Cho phép hoàn thành sau hạn để lưu đúng thực tế.
    }
}
