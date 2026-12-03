namespace BUS;

// Kiểm tra dữ liệu dùng chung; không truy cập cơ sở dữ liệu.
internal static class KiemTraDuLieuLuong
{
    public const decimal ToiDaTien = 9999999999999999.99m;

    public static (DateTime NgayBatDau, DateTime NgayKetThuc) KhoangNgayTrongThang(int thang, int nam)
    {
        if (thang is < 1 or > 12 || nam is < 1753 or > 9999)
            throw new ArgumentException("Kỳ phải có tháng từ 1 đến 12 và năm từ 1753 đến 9999.");
        return (new DateTime(nam, thang, 1), new DateTime(nam, thang, DateTime.DaysInMonth(nam, thang)));
    }

    public static string KiemTraMaBatBuoc(string id, string truong) =>
        !string.IsNullOrWhiteSpace(id) ? id : throw new ArgumentException($"Hãy chọn {truong}.");

    public static void KiemTraMaBanGhi(string id)
    {
        if (id is null)
            throw new ArgumentException("Mã bản ghi không hợp lệ.");
    }

    public static string LamSachChuoi(string gia_tri, string truong, int do_dai, bool bat_buoc = false)
    {
        string lam_sach = gia_tri.Trim();
        if (lam_sach.Length > do_dai || (bat_buoc && lam_sach.Length == 0))
            throw new ArgumentException($"{truong} phải hợp lệ và có tối đa {do_dai} ký tự.");
        return lam_sach;
    }

    public static void KiemTraSo(decimal gia_tri, string truong, decimal toi_da)
    {
        if (gia_tri < 0 || gia_tri > toi_da || LamTron(gia_tri) != gia_tri)
            throw new ArgumentException($"{truong} phải từ 0 đến {toi_da:N2}, tối đa hai chữ số thập phân.");
    }

    public static decimal LamTron(decimal gia_tri) => decimal.Round(gia_tri, 2, MidpointRounding.AwayFromZero);
}
