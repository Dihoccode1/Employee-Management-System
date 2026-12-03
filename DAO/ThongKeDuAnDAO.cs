using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DAO;

/// <summary>DAO thống kê sử dụng MyConnection; tách truy vấn Projects và ProjectDetails để không nhân bản tiền khi nối bảng con.</summary>
public sealed class ThongKeDuAnDAO(MyConnection ket_noi_bo_tao)
{
    public async Task<List<DuAn>> LayDuAnAsync(CancellationToken huy_ma_hieu = default)
    {
        var cac_muc = new List<DuAn>();
        using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync(huy_ma_hieu);
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            SELECT p.Project_ID,
                   p.Name,
                   p.StartDate,
                   p.EndDate,
                   p.Deadline,
                   p.Description,
                   p.Budget,
                   p.Department_ID,
                   p.Manager_ID,
                   p.Status,
                   d.Name AS DepartmentName,
                   e.FullName AS ManagerName
            FROM dbo.Projects p
            JOIN dbo.Departments d ON d.Department_ID = p.Department_ID
            JOIN dbo.Employees e ON e.Employee_ID = p.Manager_ID
            ORDER BY p.StartDate ASC, p.Project_ID ASC;
            """;

        using var bo_doc = await lenh.ExecuteReaderAsync(huy_ma_hieu);
        while (await bo_doc.ReadAsync(huy_ma_hieu))
        {
            cac_muc.Add(new DuAn
            {
                Ma = bo_doc.GetString(bo_doc.GetOrdinal("Project_ID")),
                Ten = bo_doc.GetString(bo_doc.GetOrdinal("Name")),
                NgayBatDau = bo_doc.GetDateTime(bo_doc.GetOrdinal("StartDate")),
                NgayKetThuc = bo_doc.IsDBNull(bo_doc.GetOrdinal("EndDate")) ? null : bo_doc.GetDateTime(bo_doc.GetOrdinal("EndDate")),
                HanHoanThanh = bo_doc.GetDateTime(bo_doc.GetOrdinal("Deadline")),
                MoTa = bo_doc.GetString(bo_doc.GetOrdinal("Description")),
                NganSach = bo_doc.GetDecimal(bo_doc.GetOrdinal("Budget")),
                MaPhongBan = bo_doc.GetString(bo_doc.GetOrdinal("Department_ID")),
                QuanLyMa = bo_doc.GetString(bo_doc.GetOrdinal("Manager_ID")),
                TrangThai = bo_doc.GetString(bo_doc.GetOrdinal("Status")),
                TenPhongBan = bo_doc.GetString(bo_doc.GetOrdinal("DepartmentName")),
                TenQuanLy = bo_doc.GetString(bo_doc.GetOrdinal("ManagerName"))
            });
        }
        return cac_muc;
    }

    public async Task<List<NguonThongKeChiTietDuAn>> LayDuAnCacChiTietChoThongKeAsync(CancellationToken huy_ma_hieu = default)
    {
        // Chỉ nối Projects và ProjectDetails để mỗi dòng phụ cấp/thưởng chỉ được tính đúng 1 lần.
        var cac_muc = new List<NguonThongKeChiTietDuAn>();
        using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync(huy_ma_hieu);
        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            SELECT pd.ProjectDetail_ID AS ProjectDetail_ID,
                   p.Project_ID AS Project_ID,
                   p.Name AS ProjectName,
                   p.StartDate AS ProjectStartDate,
                   d.Name AS DepartmentName,
                   e.FullName AS ManagerName,
                   pd.Allowance,
                   pd.Bonus
            FROM dbo.ProjectDetails pd
            JOIN dbo.Projects p ON p.Project_ID = pd.Project_ID
            JOIN dbo.Departments d ON d.Department_ID = p.Department_ID
            JOIN dbo.Employees e ON e.Employee_ID = p.Manager_ID
            ORDER BY p.Project_ID ASC, pd.ProjectDetail_ID ASC;
            """;

        using var bo_doc = await lenh.ExecuteReaderAsync(huy_ma_hieu);
        while (await bo_doc.ReadAsync(huy_ma_hieu))
        {
            cac_muc.Add(new NguonThongKeChiTietDuAn
            {
                ChiTietMa = bo_doc.GetString(bo_doc.GetOrdinal("ProjectDetail_ID")),
                MaDuAn = bo_doc.GetString(bo_doc.GetOrdinal("Project_ID")),
                TenDuAn = bo_doc.GetString(bo_doc.GetOrdinal("ProjectName")),
                DuAnBatDauNgay = bo_doc.GetDateTime(bo_doc.GetOrdinal("ProjectStartDate")),
                TenPhongBan = bo_doc.GetString(bo_doc.GetOrdinal("DepartmentName")),
                TenQuanLy = bo_doc.GetString(bo_doc.GetOrdinal("ManagerName")),
                PhuCap = bo_doc.GetDecimal(bo_doc.GetOrdinal("Allowance")),
                Thuong = bo_doc.GetDecimal(bo_doc.GetOrdinal("Bonus"))
            });
        }
        return cac_muc;
    }
}
