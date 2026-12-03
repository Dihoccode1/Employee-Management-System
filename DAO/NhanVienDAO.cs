using System.Data;
using Microsoft.Data.SqlClient;

namespace DAO;

public sealed class NhanVienDAO(MyConnection ket_noi_bo_tao)
{
    private const string ThemSql = """
        INSERT dbo.Employees(LastName, FirstName, FullName, DateOfBirth, Gender, PhoneNumber, Email,
            Department_ID, Position_ID, HireDate, Status, IsActive, CurrentBaseSalary, Degree)
        OUTPUT INSERTED.Employee_ID
        VALUES(@LastName, @FirstName, @FullName, @DateOfBirth, @Gender, @PhoneNumber, @Email,
            @DepartmentId, @PositionId, @HireDate, @Status, @IsActive, @CurrentBaseSalary, @Degree);
        """;

    // Chỉ xem số kế tiếp, không gọi NEXT VALUE FOR để tránh nhảy mã khi mở/đóng màn hình.
    public async Task<string> XemMaTiepTheoAsync(CancellationToken huy_ma_hieu = default)
    {
        using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync(huy_ma_hieu);
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            SELECT 'NV' + FORMAT(
                CASE WHEN last_used_value IS NULL THEN CONVERT(bigint, start_value)
                     ELSE CONVERT(bigint, current_value) + CONVERT(bigint, increment) END, '000')
            FROM sys.sequences
            WHERE object_id = OBJECT_ID(N'dbo.Employees_KeySequence');
            """;
        var ma_tiep_theo = await lenh.ExecuteScalarAsync(huy_ma_hieu) as string;
        if (string.IsNullOrWhiteSpace(ma_tiep_theo))
            throw new InvalidOperationException("Không đọc được bộ sinh mã nhân viên. Hãy kiểm tra cấu trúc database hiện tại.");
        return ma_tiep_theo;
    }

    public async Task<List<NhanVien>> LayDanhSachAsync(CancellationToken huy_ma_hieu = default)
    {
        using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync(huy_ma_hieu);
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = "SELECT t.*, ISNULL(d.Name,N'') AS DepartmentName, ISNULL(p.Name,N'') AS PositionName FROM dbo.Employees t LEFT JOIN dbo.Departments d ON d.Department_ID=t.Department_ID LEFT JOIN dbo.Positions p ON p.Position_ID=t.Position_ID ORDER BY t.Employee_ID;";
        var cac_muc = new List<NhanVien>();
        using var bo_doc = await lenh.ExecuteReaderAsync(huy_ma_hieu);
        while (await bo_doc.ReadAsync(huy_ma_hieu))
            cac_muc.Add(new NhanVien
            {
                Ma = bo_doc.GetString(bo_doc.GetOrdinal("Employee_ID")),
                Ho = bo_doc.GetString(bo_doc.GetOrdinal("LastName")),
                TenRieng = bo_doc.GetString(bo_doc.GetOrdinal("FirstName")),
                HoTen = bo_doc.GetString(bo_doc.GetOrdinal("FullName")),
                NgaySinh = bo_doc.GetDateTime(bo_doc.GetOrdinal("DateOfBirth")),
                GioiTinh = bo_doc.GetString(bo_doc.GetOrdinal("Gender")),
                SoDienThoai = bo_doc.GetString(bo_doc.GetOrdinal("PhoneNumber")),
                Email = bo_doc.IsDBNull(bo_doc.GetOrdinal("Email")) ? null : bo_doc.GetString(bo_doc.GetOrdinal("Email")),
                MaPhongBan = bo_doc.IsDBNull(bo_doc.GetOrdinal("Department_ID")) ? null : bo_doc.GetString(bo_doc.GetOrdinal("Department_ID")),
                MaChucVu = bo_doc.IsDBNull(bo_doc.GetOrdinal("Position_ID")) ? null : bo_doc.GetString(bo_doc.GetOrdinal("Position_ID")),
                NgayVaoLam = bo_doc.GetDateTime(bo_doc.GetOrdinal("HireDate")),
                TrangThai = bo_doc.GetString(bo_doc.GetOrdinal("Status")),
                DangHoatDong = bo_doc.GetBoolean(bo_doc.GetOrdinal("IsActive")),
                LuongCoBanHienHanh = bo_doc.GetDecimal(bo_doc.GetOrdinal("CurrentBaseSalary")),
                BangCap = bo_doc.IsDBNull(bo_doc.GetOrdinal("Degree")) ? null : bo_doc.GetString(bo_doc.GetOrdinal("Degree")),
                TenPhongBan = bo_doc.GetString(bo_doc.GetOrdinal("DepartmentName")),
                TenChucVu = bo_doc.GetString(bo_doc.GetOrdinal("PositionName"))
            });
        return cac_muc;
    }

    public async Task<bool> TonTaiAsync(string id, CancellationToken huy_ma_hieu = default)
    {
        using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync(huy_ma_hieu);
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = "SELECT COUNT(*) FROM dbo.Employees WHERE Employee_ID=@Id;";
        lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = id;
        return Convert.ToInt32(await lenh.ExecuteScalarAsync(huy_ma_hieu)) > 0;
    }

    public Task<string> ThemAsync(NhanVien muc, CancellationToken huy_ma_hieu = default) => LuuAsync(muc, true, huy_ma_hieu);

    // Một tep Excel là một lần nhập: lỗi SQL ở bất kỳ dòng nào sẽ rollback toàn bộ tep.
    public async Task ThemLoAsync(IReadOnlyList<NhanVien> cac_muc, CancellationToken huy_ma_hieu = default)
    {
        using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync(huy_ma_hieu);
        using var giao_dich = ket_noi.BeginTransaction();
        var da_luu_cac_ma = new List<string>(cac_muc.Count);
        try
        {
            foreach (NhanVien muc in cac_muc)
            {
                using var lenh = ket_noi.CreateCommand();
                lenh.Transaction = giao_dich;
                lenh.CommandText = ThemSql;
                GanThamSo(lenh, muc);
                string ma = (string)(await lenh.ExecuteScalarAsync(huy_ma_hieu))!;
                await TaoHopDongAsync(ket_noi, giao_dich, ma, huy_ma_hieu);
                da_luu_cac_ma.Add(ma);
            }
            await giao_dich.CommitAsync(huy_ma_hieu);
            // Chỉ cập nhật mã trên model sau khi cả lô đã commit thành công.
            for (int chi_so = 0; chi_so < cac_muc.Count; chi_so++) cac_muc[chi_so].Ma = da_luu_cac_ma[chi_so];
        }
        catch (SqlException ngoai_le)
        {
            await giao_dich.RollbackAsync(CancellationToken.None);
            throw HoTroThamSoNhanSu.TaoLoiGhiDuLieu(ngoai_le);
        }
    }
    public async Task SuaAsync(NhanVien muc, CancellationToken huy_ma_hieu = default) => await LuuAsync(muc, false, huy_ma_hieu);

    private async Task<string> LuuAsync(NhanVien muc, bool la_moi, CancellationToken huy_ma_hieu)
    {
        using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync(huy_ma_hieu);
        using var giao_dich = ket_noi.BeginTransaction();
        using var lenh = ket_noi.CreateCommand();
        lenh.Transaction = giao_dich;
        lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = muc.Ma;
        GanThamSo(lenh, muc);
        lenh.CommandText = la_moi
            ? ThemSql
            : """
              UPDATE dbo.Employees SET LastName=@LastName, FirstName=@FirstName, FullName=@FullName, DateOfBirth=@DateOfBirth, Gender=@Gender, PhoneNumber=@PhoneNumber, Email=@Email, Department_ID=@DepartmentId, Position_ID=@PositionId, HireDate=@HireDate, Status=@Status, IsActive=@IsActive, CurrentBaseSalary=@CurrentBaseSalary, Degree=@Degree WHERE Employee_ID=@Id;
              IF @@ROWCOUNT=0 THROW 50002,N'Không tìm thấy bản ghi cần cập nhật.',1;

              SELECT @Id;
              """;
        try
        {
            string da_luu_ma = (string)(await lenh.ExecuteScalarAsync(huy_ma_hieu))!;
            if (la_moi)
                await TaoHopDongAsync(ket_noi, giao_dich, da_luu_ma, huy_ma_hieu);
            await giao_dich.CommitAsync(huy_ma_hieu);
            muc.Ma = da_luu_ma;
            return da_luu_ma;
        }
        catch (SqlException ngoai_le)
        {
            await giao_dich.RollbackAsync(huy_ma_hieu);
            throw HoTroThamSoNhanSu.TaoLoiGhiDuLieu(ngoai_le);
        }
    }

    // Nhân viên và hợp đồng đầu tiên cùng thành công hoặc cùng rollback.
    // Lấy ngày vào làm/lương từ dòng vừa lưu, mã hợp đồng do SQL tự sinh.
    private static async Task TaoHopDongAsync(SqlConnection ket_noi, SqlTransaction giao_dich,
        string ma_nhan_vien, CancellationToken huy_ma_hieu)
    {
        using var lenh = ket_noi.CreateCommand();
        lenh.Transaction = giao_dich;
        lenh.CommandText = """
            INSERT dbo.Contracts (Employee_ID, StartDate, EndDate, BaseSalary, ContractType, Status)
            SELECT e.Employee_ID, e.HireDate, NULL, e.CurrentBaseSalary,
                N'Không xác định thời hạn',
                CASE WHEN e.IsActive=1 THEN N'Còn hiệu lực' ELSE N'Đã chấm dứt' END
            FROM dbo.Employees AS e
            WHERE e.Employee_ID=@Ma
                AND NOT EXISTS (SELECT 1 FROM dbo.Contracts AS c WHERE c.Employee_ID=e.Employee_ID);
            """;
        lenh.Parameters.Add("@Ma", SqlDbType.VarChar, 25).Value = ma_nhan_vien;
        await lenh.ExecuteNonQueryAsync(huy_ma_hieu);
    }

    public async Task XoaAsync(string id, CancellationToken huy_ma_hieu = default)
    {
        using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync(huy_ma_hieu);
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = "DELETE dbo.Employees WHERE Employee_ID=@Id;";
        lenh.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = id;
        try
        {
            if (await lenh.ExecuteNonQueryAsync(huy_ma_hieu) == 0)
                throw new InvalidOperationException("Không tìm thấy bản ghi cần xóa.");
        }
        catch (SqlException ngoai_le) { throw HoTroThamSoNhanSu.TaoLoiGhiDuLieu(ngoai_le); }
    }

    private static void GanThamSo(SqlCommand lenh, NhanVien muc)
    {
        lenh.Parameters.Add("@LastName", SqlDbType.NVarChar, 100).Value = muc.Ho;
        lenh.Parameters.Add("@FirstName", SqlDbType.NVarChar, 50).Value = muc.TenRieng;
        lenh.Parameters.Add("@FullName", SqlDbType.NVarChar, 150).Value = muc.HoTen;
        lenh.Parameters.Add("@DateOfBirth", SqlDbType.Date).Value = muc.NgaySinh.Date;
        lenh.Parameters.Add("@Gender", SqlDbType.NVarChar, 20).Value = muc.GioiTinh;
        lenh.Parameters.Add("@PhoneNumber", SqlDbType.VarChar, 20).Value = muc.SoDienThoai;
        lenh.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value = (object?)muc.Email ?? DBNull.Value;
        lenh.Parameters.Add("@DepartmentId", SqlDbType.VarChar, 25).Value = (object?)muc.MaPhongBan ?? DBNull.Value;
        lenh.Parameters.Add("@PositionId", SqlDbType.VarChar, 25).Value = (object?)muc.MaChucVu ?? DBNull.Value;
        lenh.Parameters.Add("@HireDate", SqlDbType.Date).Value = muc.NgayVaoLam.Date;
        lenh.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = muc.TrangThai;
        lenh.Parameters.Add("@IsActive", SqlDbType.Bit).Value = muc.DangHoatDong;
        HoTroThamSoNhanSu.ThemThamSoTien(lenh, "@CurrentBaseSalary", muc.LuongCoBanHienHanh);
        lenh.Parameters.Add("@Degree", SqlDbType.NVarChar, 100).Value = (object?)muc.BangCap ?? DBNull.Value;
    }
}
