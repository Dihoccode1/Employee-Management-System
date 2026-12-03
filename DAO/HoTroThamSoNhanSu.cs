using System;
using System.Collections.Concurrent;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

namespace DAO;

/// <summary>Hàm hỗ trợ tham số SQL, ánh xạ lỗi ràng buộc và bảo đảm cột ERD tương thích trên CSDL.</summary>
internal static class HoTroThamSoNhanSu
{
    private static readonly ConcurrentDictionary<string, bool> _da_xac_minh_cac_ket_noi = new(StringComparer.Ordinal);

    public static void ThemThamSoTien(SqlCommand lenh, string tham_so_ten, decimal gia_tri, byte do_chinh_xac = 18, byte ti_le = 2)
    {
        SqlParameter tham_so = lenh.Parameters.Add(tham_so_ten, SqlDbType.Decimal);
        tham_so.Precision = do_chinh_xac;
        tham_so.Scale = ti_le;
        tham_so.Value = gia_tri;
    }

    public static void ThemChoPhepNullThapPhan(SqlCommand lenh, string tham_so_ten, decimal? gia_tri, byte do_chinh_xac = 18, byte ti_le = 2)
    {
        SqlParameter tham_so = lenh.Parameters.Add(tham_so_ten, SqlDbType.Decimal);
        tham_so.Precision = do_chinh_xac;
        tham_so.Scale = ti_le;
        tham_so.Value = (object?)gia_tri ?? DBNull.Value;
    }

    public static Exception TaoLoiGhiDuLieu(SqlException ngoai_le) => ngoai_le.Number switch
    {
        2601 or 2627 => new InvalidOperationException("Mã bản ghi đã tồn tại trong hệ thống. Vui lòng nhập mã khác.", ngoai_le),
        547 => new InvalidOperationException("Dữ liệu nhập vi phạm ràng buộc dữ liệu hoặc tham chiếu không tồn tại.", ngoai_le),
        _ => new InvalidOperationException("Không thể lưu dữ liệu vào cơ sở dữ liệu.", ngoai_le)
    };

    /// <summary>Đảm bảo các cột ERD nhóm Nhân sự tồn tại nếu CSDL đang dùng schema 01 cũ.</summary>
    public static async Task DamBaoLuocDoAsync(SqlConnection ket_noi, CancellationToken huy_ma_hieu = default)
    {
        string khoa = ket_noi.ConnectionString;
        if (_da_xac_minh_cac_ket_noi.ContainsKey(khoa))
            return;

        using var kiem_tra_lenh = ket_noi.CreateCommand();
        kiem_tra_lenh.CommandText = """
            SELECT CASE
                WHEN COL_LENGTH(N'dbo.Departments', N'Description') IS NOT NULL
                 AND COL_LENGTH(N'dbo.Positions', N'AllowanceAmount') IS NOT NULL
                 AND COL_LENGTH(N'dbo.Employees', N'CurrentBaseSalary') IS NOT NULL
                 AND COL_LENGTH(N'dbo.Employees', N'Degree') IS NOT NULL
                THEN 1 ELSE 0
            END;
            """;

        int la_san_sang = Convert.ToInt32(await kiem_tra_lenh.ExecuteScalarAsync(huy_ma_hieu));
        if (la_san_sang == 0)
        {
            // Bổ sung từng cột còn thiếu trước khi thực hiện UPDATE đồng bộ dữ liệu cũ.
            using var thay_doi_lenh = ket_noi.CreateCommand();
            thay_doi_lenh.CommandText = """
                IF COL_LENGTH(N'dbo.Departments', N'Description') IS NULL
                    ALTER TABLE dbo.Departments ADD Description NVARCHAR(500) NOT NULL CONSTRAINT DF_Departments_Description DEFAULT (N'');
                IF COL_LENGTH(N'dbo.Positions', N'Description') IS NULL
                    ALTER TABLE dbo.Positions ADD Description NVARCHAR(500) NOT NULL CONSTRAINT DF_Positions_Description DEFAULT (N'');
                IF COL_LENGTH(N'dbo.Positions', N'AllowanceAmount') IS NULL
                    ALTER TABLE dbo.Positions ADD AllowanceAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Positions_AllowanceAmount DEFAULT (0)
                        CONSTRAINT CK_Positions_AllowanceAmount CHECK (AllowanceAmount >= 0);
                IF COL_LENGTH(N'dbo.Employees', N'LastName') IS NULL
                    ALTER TABLE dbo.Employees ADD LastName NVARCHAR(100) NOT NULL CONSTRAINT DF_Employees_LastName DEFAULT (N'');
                IF COL_LENGTH(N'dbo.Employees', N'FirstName') IS NULL
                    ALTER TABLE dbo.Employees ADD FirstName NVARCHAR(50) NOT NULL CONSTRAINT DF_Employees_FirstName DEFAULT (N'');
                IF COL_LENGTH(N'dbo.Employees', N'DateOfBirth') IS NULL
                    ALTER TABLE dbo.Employees ADD DateOfBirth DATE NOT NULL CONSTRAINT DF_Employees_DateOfBirth DEFAULT ('2000-01-01');
                IF COL_LENGTH(N'dbo.Employees', N'Gender') IS NULL
                    ALTER TABLE dbo.Employees ADD Gender NVARCHAR(20) NOT NULL CONSTRAINT DF_Employees_Gender DEFAULT (N'Nam');
                IF COL_LENGTH(N'dbo.Employees', N'PhoneNumber') IS NULL
                    ALTER TABLE dbo.Employees ADD PhoneNumber VARCHAR(20) NOT NULL CONSTRAINT DF_Employees_PhoneNumber DEFAULT ('');
                IF COL_LENGTH(N'dbo.Employees', N'Status') IS NULL
                    ALTER TABLE dbo.Employees ADD Status NVARCHAR(50) NOT NULL CONSTRAINT DF_Employees_Status DEFAULT (N'Đang làm việc');
                IF COL_LENGTH(N'dbo.Employees', N'CurrentBaseSalary') IS NULL
                    ALTER TABLE dbo.Employees ADD CurrentBaseSalary DECIMAL(18,2) NOT NULL CONSTRAINT DF_Employees_CurrentBaseSalary DEFAULT (0)
                        CONSTRAINT CK_Employees_CurrentBaseSalary CHECK (CurrentBaseSalary >= 0);
                IF COL_LENGTH(N'dbo.Employees', N'Degree') IS NULL
                    ALTER TABLE dbo.Employees ADD Degree NVARCHAR(100) NULL;
                IF COL_LENGTH(N'dbo.Employees', N'CreatedAt') IS NULL
                    ALTER TABLE dbo.Employees ADD CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Employees_CreatedAt DEFAULT (SYSUTCDATETIME());
                """;
            await thay_doi_lenh.ExecuteNonQueryAsync(huy_ma_hieu);
        }

        _da_xac_minh_cac_ket_noi[khoa] = true;
    }
}
