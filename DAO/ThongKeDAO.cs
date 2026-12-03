namespace DAO;

// Dùng lại DAO thực thể và cùng MyConnection, không lặp câu SQL trong GUI/BUS.
public sealed class ThongKeDAO(MyConnection ket_noi_bo_tao)
{
    public async Task<NguonDuLieuThongKe> DocAsync(string bao_cao_loai, CancellationToken huy_ma_hieu = default)
    {
        huy_ma_hieu.ThrowIfCancellationRequested();
        NguonDuLieuThongKe nguon = bao_cao_loai switch
        {
            "PAYROLL" => new() { BangLuong = await new BangLuongDAO(ket_noi_bo_tao).DocDanhSachAsync() },
            "PAYROLL_DEPARTMENT" => new()
            {
                BangLuong = await new BangLuongDAO(ket_noi_bo_tao).DocDanhSachAsync(),
                DanhSachNhanVien = await new NhanVienDAO(ket_noi_bo_tao).LayDanhSachAsync(huy_ma_hieu)
            },
            "EMPLOYEES" => new() { DanhSachNhanVien = await new NhanVienDAO(ket_noi_bo_tao).LayDanhSachAsync(huy_ma_hieu) },
            "ATTENDANCE" => new() { ChamCong = await new ChamCongThangDAO(ket_noi_bo_tao).LayDanhSachAsync() },
            _ => throw new ArgumentException("Loại thống kê không hợp lệ.")
        };
        huy_ma_hieu.ThrowIfCancellationRequested();
        return nguon;
    }
}
