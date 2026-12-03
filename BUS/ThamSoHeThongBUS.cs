using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using DAO;

namespace BUS;

/// <summary>Nghiệp vụ quản lý tham số hệ thống: kiểm tra kiểu dữ liệu, miền giá trị và tìm kiếm trên ArrayList.</summary>
// Xử lý nghiệp vụ tham số hệ thống cho ManHinhThamSoHeThong.cs, truy cập dữ liệu qua lớp DAO tương ứng.
public sealed class ThamSoHeThongBUS
{
    private readonly IThamSoHeThongDAO _du_lieu_truy_cap;

    // TƯ DUY: Nhận đối tượng truy cập dữ liệu để khởi tạo dịch vụ.
    public ThamSoHeThongBUS(IThamSoHeThongDAO dao)
    {
        // Bước 1: Giữ DAO để các thao tác nghiệp vụ dùng chung.
        _du_lieu_truy_cap = dao;
    }

    private static readonly string[] _duoc_phep_cac_loai = ["INT", "DECIMAL", "STRING"];

    // TƯ DUY: Trả về danh sách tham số hệ thống đã lưu.
    public Task<List<ThamSoHeThong>> LayDanhSachAsync(CancellationToken huy_ma_hieu = default)
    {
        // Bước 1: Đọc dữ liệu từ nguồn hiện tại rồi chuyển cho nơi gọi.
        return _du_lieu_truy_cap.LayDanhSachAsync(huy_ma_hieu);
    }

    // TƯ DUY: Nhận mã và trả về tham số hệ thống tương ứng hoặc giá trị rỗng.
    public Task<ThamSoHeThong?> LayTheoMaAsync(string ma, CancellationToken huy_ma_hieu = default)
    {
        // Bước 1: Dùng mã đã truyền để xác định bản ghi cần lấy.
        if (string.IsNullOrWhiteSpace(ma))
            throw new ArgumentException("Mã tham số không được để trống.");
        return _du_lieu_truy_cap.LayTheoMaAsync(ma.Trim().ToUpperInvariant(), huy_ma_hieu);
    }

    // TƯ DUY: Nhận hồ sơ để thêm tham số hệ thống và trả về kết quả ghi.
    public async Task<string> ThemAsync(ThamSoHeThong muc, CancellationToken huy_ma_hieu = default)
    {
        // Bước 1: Chuẩn bị thuộc tính của hồ sơ mới trước khi ghi.
        KiemTraVaChuanHoa(muc);
        if (await _du_lieu_truy_cap.TonTaiAsync(muc.Ma, huy_ma_hieu))
            throw new InvalidOperationException($"Mã tham số '{muc.Ma}' đã tồn tại trong hệ thống.");

        await _du_lieu_truy_cap.ThemAsync(muc, huy_ma_hieu);
        return muc.Ma;
    }

    // TƯ DUY: Nhận hồ sơ cần sửa và hoàn tất cập nhật tham số hệ thống.
    public async Task<string> SuaAsync(ThamSoHeThong muc, CancellationToken huy_ma_hieu = default)
    {
        // Bước 1: Dùng mã của hồ sơ để xác định bản ghi cần cập nhật.
        KiemTraVaChuanHoa(muc);
        if (!await _du_lieu_truy_cap.TonTaiAsync(muc.Ma, huy_ma_hieu))
            throw new InvalidOperationException($"Không tìm thấy tham số '{muc.Ma}' để cập nhật.");

        await _du_lieu_truy_cap.SuaAsync(muc, huy_ma_hieu);
        return muc.Ma;
    }

    // TƯ DUY: Nhận dữ liệu tham số hệ thống, trả về kết quả lưu hoặc báo lỗi.
    public Task<string> LuuAsync(ThamSoHeThong muc, bool la_sua_che_do = false, CancellationToken huy_ma_hieu = default)
    {
        // Bước 1: Kiểm tra dữ liệu hoặc chuẩn bị tham số trước khi ghi.
        return la_sua_che_do ? SuaAsync(muc, huy_ma_hieu) : ThemAsync(muc, huy_ma_hieu);
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa tham số hệ thống.
    public Task XoaAsync(string ma, CancellationToken huy_ma_hieu = default)
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        if (string.IsNullOrWhiteSpace(ma))
            throw new ArgumentException("Vui lòng chọn mã tham số cần xóa.");
        return _du_lieu_truy_cap.XoaAsync(ma.Trim().ToUpperInvariant(), huy_ma_hieu);
    }

    /// <summary>Đọc giá trị số thập phân của tham số từ CSDL để sử dụng tại các màn hình nghiệp vụ.</summary>
    // TƯ DUY: Nhận mã tham số và giá trị dự phòng, trả về tham số dưới dạng số.
    public async Task<decimal> LayGiaTriThapPhanAsync(string ma, decimal mac_dinh_gia_tri, CancellationToken huy_ma_hieu = default)
    {
        // Bước 1: Tìm cấu hình rồi dùng giá trị dự phòng khi thiếu hoặc không đọc được.
        ThamSoHeThong? tham_so = await _du_lieu_truy_cap.LayTheoMaAsync(ma.Trim().ToUpperInvariant(), huy_ma_hieu);
        if (tham_so is null)
            return mac_dinh_gia_tri;

        return ThuPhanTichThapPhan(tham_so.GiaTri, out decimal da_phan_tich_gia_tri) ? da_phan_tich_gia_tri : mac_dinh_gia_tri;
    }

    /// <summary>Đọc giá trị số nguyên của tham số từ CSDL (ví dụ: STANDARD_WORK_DAYS).</summary>
    // TƯ DUY: Nhận mã tham số và giá trị dự phòng, trả về tham số dưới dạng số.
    public async Task<int> LayGiaTriNguyenAsync(string ma, int mac_dinh_gia_tri, CancellationToken huy_ma_hieu = default)
    {
        // Bước 1: Tìm cấu hình rồi dùng giá trị dự phòng khi thiếu hoặc không đọc được.
        ThamSoHeThong? tham_so = await _du_lieu_truy_cap.LayTheoMaAsync(ma.Trim().ToUpperInvariant(), huy_ma_hieu);
        if (tham_so is null)
            return mac_dinh_gia_tri;

        return int.TryParse(tham_so.GiaTri.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int da_phan_tich_gia_tri)
            ? da_phan_tich_gia_tri
            : mac_dinh_gia_tri;
    }

    // TƯ DUY: Nhận danh sách và điều kiện, trả về các tham số hệ thống phù hợp.
    public ArrayList TimKiem(ArrayList nguon, string? tu_khoa_nhap)
    {
        // Bước 1: Duyệt dữ liệu nguồn và giữ những dòng đáp ứng điều kiện.
        var ket_qua = new ArrayList();
        string tu_khoa = tu_khoa_nhap?.Trim() ?? string.Empty;
        foreach (object? doi_tuong in nguon)
        {
            if (doi_tuong is not ThamSoHeThong muc)
                continue;

            if (tu_khoa.Length == 0
                || muc.Ma.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase)
                || muc.Ten.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase)
                || muc.GiaTri.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase)
                || muc.MoTa.Contains(tu_khoa, StringComparison.OrdinalIgnoreCase))
            {
                ket_qua.Add(muc);
            }
        }
        return ket_qua;
    }

    // TƯ DUY: Nhận hồ sơ tham số hệ thống, chuẩn hóa và báo lỗi nếu vi phạm quy tắc.
    private static void KiemTraVaChuanHoa(ThamSoHeThong muc)
    {
        // Bước 1: Chuẩn hóa các trường trước khi kiểm tra các giới hạn.
        ArgumentNullException.ThrowIfNull(muc);

        muc.Ma = (muc.Ma?.Trim() ?? string.Empty).ToUpperInvariant();
        muc.Ten = muc.Ten?.Trim() ?? string.Empty;
        muc.GiaTri = muc.GiaTri?.Trim() ?? string.Empty;
        muc.GiaTriLoai = (muc.GiaTriLoai?.Trim() ?? "DECIMAL").ToUpperInvariant();
        muc.MoTa = muc.MoTa?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(muc.Ma) || muc.Ma.Length > 50)
            throw new ArgumentException("Mã tham số bắt buộc nhập và tối đa 50 ký tự.");
        if (string.IsNullOrWhiteSpace(muc.Ten) || muc.Ten.Length > 150)
            throw new ArgumentException("Tên tham số bắt buộc nhập và tối đa 150 ký tự.");
        if (string.IsNullOrWhiteSpace(muc.GiaTri) || muc.GiaTri.Length > 200)
            throw new ArgumentException("Giá trị tham số bắt buộc nhập và tối đa 200 ký tự.");
        if (!_duoc_phep_cac_loai.Contains(muc.GiaTriLoai))
            throw new ArgumentException("Kiểu dữ liệu chỉ hỗ trợ INT, DECIMAL hoặc STRING.");
        if (muc.ToiThieuGiaTri.HasValue && muc.ToiDaGiaTri.HasValue && muc.ToiThieuGiaTri.Value > muc.ToiDaGiaTri.Value)
            throw new ArgumentException("Giá trị tối thiểu không được lớn hơn giá trị tối đa.");
        if (muc.MoTa.Length > 500)
            throw new ArgumentException("Mô tả tham số tối đa 500 ký tự.");

        KiemTraCoKieuGiaTri(muc);
    }

    // TƯ DUY: Nhận tham số đã chuẩn hóa, kiểm tra và định dạng lại giá trị số.
    private static void KiemTraCoKieuGiaTri(ThamSoHeThong muc)
    {
        // Bước 1: Dùng cách đọc số riêng cho INT và DECIMAL rồi kiểm tra giới hạn.
        // Kiểm tra kiểu dữ liệu và miền giá trị [ToiThieuGiaTri, ToiDaGiaTri] ngay ở BUS.
        if (muc.GiaTriLoai == "INT")
        {
            if (!int.TryParse(muc.GiaTri, NumberStyles.Integer, CultureInfo.InvariantCulture, out int nguyen_gia_tri))
                throw new ArgumentException($"Tham số '{muc.Ma}' yêu cầu kiểu số nguyên (INT).");

            KiemTraKhoang(muc.Ma, nguyen_gia_tri, muc.ToiThieuGiaTri, muc.ToiDaGiaTri);
            muc.GiaTri = nguyen_gia_tri.ToString(CultureInfo.InvariantCulture);
        }
        else if (muc.GiaTriLoai == "DECIMAL")
        {
            if (!ThuPhanTichThapPhan(muc.GiaTri, out decimal thap_phan_gia_tri))
                throw new ArgumentException($"Tham số '{muc.Ma}' yêu cầu kiểu số (DECIMAL).");

            KiemTraKhoang(muc.Ma, thap_phan_gia_tri, muc.ToiThieuGiaTri, muc.ToiDaGiaTri);
            muc.GiaTri = thap_phan_gia_tri.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }

    // TƯ DUY: Nhận tên tham số, giá trị và hai giới hạn để kiểm tra phạm vi.
    private static void KiemTraKhoang(string ma, decimal gia_tri, decimal? toi_thieu_gia_tri, decimal? toi_da_gia_tri)
    {
        // Bước 1: So sánh riêng từng giới hạn đã được khai báo.
        if (toi_thieu_gia_tri.HasValue && gia_tri < toi_thieu_gia_tri.Value)
            throw new ArgumentException($"Giá trị tham số '{ma}' phải lớn hơn hoặc bằng {toi_thieu_gia_tri.Value:N0}.");
        if (toi_da_gia_tri.HasValue && gia_tri > toi_da_gia_tri.Value)
            throw new ArgumentException($"Giá trị tham số '{ma}' phải nhỏ hơn hoặc bằng {toi_da_gia_tri.Value:N0}.");
    }

    // TƯ DUY: Nhận nội dung ô để đọc thành số thập phân.
    private static bool ThuPhanTichThapPhan(string goc_gia_tri, out decimal ket_qua)
    {
        // Bước 1: Bỏ khoảng trắng và thử định dạng số mà màn hình hỗ trợ.
        string da_chuan_hoa = goc_gia_tri.Trim().Replace(" ", string.Empty);
        return decimal.TryParse(da_chuan_hoa, NumberStyles.Number, CultureInfo.InvariantCulture, out ket_qua)
               || decimal.TryParse(da_chuan_hoa, NumberStyles.Number, CultureInfo.CurrentCulture, out ket_qua);
    }
}
