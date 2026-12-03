using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

namespace DAO;

/// <summary>Truy xuất bảng tham số nghiệp vụ dbo.SystemParameters qua MyConnection và SqlParameter.</summary>
public sealed class ThamSoHeThongDAO(MyConnection ket_noi_bo_tao) : IThamSoHeThongDAO
{
    private static readonly ConcurrentDictionary<string, bool> _da_khoi_tao_cac_ket_noi = new(StringComparer.Ordinal);

    public async Task<List<ThamSoHeThong>> LayDanhSachAsync(CancellationToken huy_ma_hieu = default)
    {
        var cac_muc = new List<ThamSoHeThong>();
        using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync(huy_ma_hieu);
        await DamBaoBangAsync(ket_noi, huy_ma_hieu);

        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            SELECT Parameter_ID, Name, Value, ValueType, MinValue, MaxValue, Description, UpdatedAt
            FROM dbo.SystemParameters
            ORDER BY Parameter_ID ASC;
            """;

        using var bo_doc = await lenh.ExecuteReaderAsync(huy_ma_hieu);
        while (await bo_doc.ReadAsync(huy_ma_hieu))
            cac_muc.Add(DocMotDong(bo_doc));

        return cac_muc;
    }

    public async Task<ThamSoHeThong?> LayTheoMaAsync(string ma, CancellationToken huy_ma_hieu = default)
    {
        using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync(huy_ma_hieu);
        await DamBaoBangAsync(ket_noi, huy_ma_hieu);

        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            SELECT Parameter_ID, Name, Value, ValueType, MinValue, MaxValue, Description, UpdatedAt
            FROM dbo.SystemParameters
            WHERE Parameter_ID = @Code;
            """;
        lenh.Parameters.Add("@Code", SqlDbType.VarChar, 50).Value = ma;

        using var bo_doc = await lenh.ExecuteReaderAsync(huy_ma_hieu);
        if (await bo_doc.ReadAsync(huy_ma_hieu))
            return DocMotDong(bo_doc);

        return null;
    }

    public async Task<bool> TonTaiAsync(string ma, CancellationToken huy_ma_hieu = default)
    {
        using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync(huy_ma_hieu);
        await DamBaoBangAsync(ket_noi, huy_ma_hieu);

        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = "SELECT COUNT(1) FROM dbo.SystemParameters WHERE Parameter_ID = @Code;";
        lenh.Parameters.Add("@Code", SqlDbType.VarChar, 50).Value = ma;
        return Convert.ToInt32(await lenh.ExecuteScalarAsync(huy_ma_hieu)) > 0;
    }

    public async Task ThemAsync(ThamSoHeThong muc, CancellationToken huy_ma_hieu = default)
    {
        using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync(huy_ma_hieu);
        await DamBaoBangAsync(ket_noi, huy_ma_hieu);

        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            INSERT INTO dbo.SystemParameters (Parameter_ID, Name, Value, ValueType, MinValue, MaxValue, Description, UpdatedAt)
            VALUES (@Code, @Name, @Value, @ValueType, @MinValue, @MaxValue, @Description, SYSUTCDATETIME());
            """;
        GanThamSo(lenh, muc);

        try
        {
            await lenh.ExecuteNonQueryAsync(huy_ma_hieu);
        }
        catch (SqlException ngoai_le)
        {
            throw HoTroThamSoNhanSu.TaoLoiGhiDuLieu(ngoai_le);
        }
    }

    public async Task SuaAsync(ThamSoHeThong muc, CancellationToken huy_ma_hieu = default)
    {
        using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync(huy_ma_hieu);
        await DamBaoBangAsync(ket_noi, huy_ma_hieu);

        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            UPDATE dbo.SystemParameters
            SET Name = @Name,
                Value = @Value,
                ValueType = @ValueType,
                MinValue = @MinValue,
                MaxValue = @MaxValue,
                Description = @Description,
                UpdatedAt = SYSUTCDATETIME()
            WHERE Parameter_ID = @Code;
            """;
        GanThamSo(lenh, muc);

        try
        {
            if (await lenh.ExecuteNonQueryAsync(huy_ma_hieu) == 0)
                throw new InvalidOperationException("Mã tham số nghiệp vụ không tồn tại.");
        }
        catch (SqlException ngoai_le)
        {
            throw HoTroThamSoNhanSu.TaoLoiGhiDuLieu(ngoai_le);
        }
    }

    public async Task XoaAsync(string ma, CancellationToken huy_ma_hieu = default)
    {
        using var ket_noi = ket_noi_bo_tao.TaoKetNoi();
        await ket_noi.OpenAsync(huy_ma_hieu);
        await DamBaoBangAsync(ket_noi, huy_ma_hieu);

        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = "DELETE FROM dbo.SystemParameters WHERE Parameter_ID = @Code;";
        lenh.Parameters.Add("@Code", SqlDbType.VarChar, 50).Value = ma;

        if (await lenh.ExecuteNonQueryAsync(huy_ma_hieu) == 0)
            throw new InvalidOperationException("Mã tham số nghiệp vụ không tồn tại.");
    }

    private static ThamSoHeThong DocMotDong(SqlDataReader bo_doc) => new()
    {
        Ma = bo_doc.GetString(bo_doc.GetOrdinal("Parameter_ID")),
        Ten = bo_doc.GetString(bo_doc.GetOrdinal("Name")),
        GiaTri = bo_doc.GetString(bo_doc.GetOrdinal("Value")),
        GiaTriLoai = bo_doc.GetString(bo_doc.GetOrdinal("ValueType")),
        ToiThieuGiaTri = bo_doc.IsDBNull(bo_doc.GetOrdinal("MinValue")) ? null : bo_doc.GetDecimal(bo_doc.GetOrdinal("MinValue")),
        ToiDaGiaTri = bo_doc.IsDBNull(bo_doc.GetOrdinal("MaxValue")) ? null : bo_doc.GetDecimal(bo_doc.GetOrdinal("MaxValue")),
        MoTa = bo_doc.IsDBNull(bo_doc.GetOrdinal("Description")) ? string.Empty : bo_doc.GetString(bo_doc.GetOrdinal("Description")),
        CapNhatLuc = bo_doc.GetDateTime(bo_doc.GetOrdinal("UpdatedAt"))
    };

    private static void GanThamSo(SqlCommand lenh, ThamSoHeThong muc)
    {
        lenh.Parameters.Add("@Code", SqlDbType.VarChar, 50).Value = muc.Ma;
        lenh.Parameters.Add("@Name", SqlDbType.NVarChar, 150).Value = muc.Ten;
        lenh.Parameters.Add("@Value", SqlDbType.NVarChar, 200).Value = muc.GiaTri;
        lenh.Parameters.Add("@ValueType", SqlDbType.VarChar, 20).Value = muc.GiaTriLoai;
        HoTroThamSoNhanSu.ThemChoPhepNullThapPhan(lenh, "@MinValue", muc.ToiThieuGiaTri);
        HoTroThamSoNhanSu.ThemChoPhepNullThapPhan(lenh, "@MaxValue", muc.ToiDaGiaTri);
        lenh.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = muc.MoTa;
    }

    private static async Task DamBaoBangAsync(SqlConnection ket_noi, CancellationToken huy_ma_hieu)
    {
        string khoa = ket_noi.ConnectionString;
        if (_da_khoi_tao_cac_ket_noi.ContainsKey(khoa))
            return;

        using var lenh = ket_noi.CreateCommand();
        lenh.CommandText = """
            IF OBJECT_ID(N'dbo.SystemParameters', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.SystemParameters (
                    Parameter_ID VARCHAR(50) NOT NULL PRIMARY KEY,
                    Name NVARCHAR(150) NOT NULL,
                    Value NVARCHAR(200) NOT NULL,
                    ValueType VARCHAR(20) NOT NULL CONSTRAINT DF_SystemParameters_ValueType DEFAULT ('DECIMAL'),
                    MinValue DECIMAL(18,2) NULL,
                    MaxValue DECIMAL(18,2) NULL,
                    Description NVARCHAR(500) NOT NULL CONSTRAINT DF_SystemParameters_Description DEFAULT (N''),
                    UpdatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_SystemParameters_UpdatedAt DEFAULT (SYSUTCDATETIME())
                );
            END;

            IF NOT EXISTS (SELECT 1 FROM dbo.SystemParameters WHERE Parameter_ID = 'STANDARD_WORK_DAYS')
                INSERT INTO dbo.SystemParameters (Parameter_ID, Name, Value, ValueType, MinValue, MaxValue, Description)
                VALUES ('STANDARD_WORK_DAYS', N'Số ngày công chuẩn trong tháng', '26', 'INT', 1, 31, N'Số ngày công chuẩn dùng tính chấm công và lương tháng');
            IF NOT EXISTS (SELECT 1 FROM dbo.SystemParameters WHERE Parameter_ID = 'STANDARD_WORK_HOURS')
                INSERT INTO dbo.SystemParameters (Parameter_ID, Name, Value, ValueType, MinValue, MaxValue, Description)
                VALUES ('STANDARD_WORK_HOURS', N'Số giờ làm việc chuẩn mỗi ngày', '8', 'DECIMAL', 1, 24, N'Số giờ làm việc tiêu chuẩn trong một ngày');
            IF NOT EXISTS (SELECT 1 FROM dbo.SystemParameters WHERE Parameter_ID = 'MIN_BASE_SALARY')
                INSERT INTO dbo.SystemParameters (Parameter_ID, Name, Value, ValueType, MinValue, MaxValue, Description)
                VALUES ('MIN_BASE_SALARY', N'Lương cơ bản tối thiểu', '4960000', 'DECIMAL', 0, 1000000000, N'Mức lương cơ bản tối thiểu áp dụng khi lập hồ sơ nhân viên và hợp đồng');
            IF NOT EXISTS (SELECT 1 FROM dbo.SystemParameters WHERE Parameter_ID = 'MAX_OVERTIME_HOURS_MONTH')
                INSERT INTO dbo.SystemParameters (Parameter_ID, Name, Value, ValueType, MinValue, MaxValue, Description)
                VALUES ('MAX_OVERTIME_HOURS_MONTH', N'Số giờ tăng ca tối đa/tháng', '40', 'DECIMAL', 0, 200, N'Giới hạn giờ làm thêm hợp lệ trong một tháng');
            IF NOT EXISTS (SELECT 1 FROM dbo.SystemParameters WHERE Parameter_ID = 'LATE_THRESHOLD_MINUTES')
                INSERT INTO dbo.SystemParameters (Parameter_ID, Name, Value, ValueType, MinValue, MaxValue, Description)
                VALUES ('LATE_THRESHOLD_MINUTES', N'Số phút trễ cho phép', '15', 'INT', 0, 120, N'Số phút đi trễ tối đa trước khi ghi nhận đi muộn');
            """;
        await lenh.ExecuteNonQueryAsync(huy_ma_hieu);
        _da_khoi_tao_cac_ket_noi[khoa] = true;
    }
}
