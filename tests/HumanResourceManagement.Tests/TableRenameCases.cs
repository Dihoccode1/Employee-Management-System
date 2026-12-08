using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace HumanResourceManagement.Tests;

internal static class TableRenameCases
{
    private static readonly (string OldName, string NewName)[] Names =
    [
        ("Departments", "PhongBan"), ("Positions", "ChucVu"), ("Employees", "NhanVien"),
        ("Contracts", "HopDong"), ("SystemParameters", "ThamSoHeThong"), ("Projects", "DuAn"),
        ("ProjectDetails", "ChiTietDuAn"), ("ProjectTasks", "CongViec"), ("Assignments", "PhanCong"),
        ("AttendanceStatuses", "TrangThaiChamCong"), ("Attendance", "ChamCongNgay"),
        ("MonthlyAttendance", "ChamCongThang"), ("SeniorityAllowanceRules", "QuyDinhPhuCap"),
        ("EmployeeSeniorityAllowances", "PhuCapNhanVien"), ("RewardRules", "QuyDinhKhenThuong"),
        ("EmployeeRewards", "KhenThuongNhanVien"), ("Payroll", "BangLuong"), ("PenaltyRules", "QuyDinhPhat")
    ];

    // Chỉ chạy trên database tạm do SqlIntegration tạo, không đụng database của ứng dụng.
    public static async Task RunAsync(string connection_string, string origin)
    {
        using var connection = new SqlConnection(connection_string);
        await connection.OpenAsync();
        string script = await File.ReadAllTextAsync(Path.Combine(origin, "database", "19_VietnameseTableNames.sql"));
        script = script.Replace("HumanResourceManagement", connection.Database);
        foreach (var (old_name, new_name) in Names)
        {
            using var rename = new SqlCommand("EXEC sys.sp_rename @objname, @newname, N'OBJECT';", connection);
            rename.Parameters.AddWithValue("@objname", "dbo." + new_name);
            rename.Parameters.AddWithValue("@newname", old_name);
            await rename.ExecuteNonQueryAsync();
        }

        var snapshots = new Dictionary<string, (int Id, string Data, string Schema)>();
        foreach (var (old_name, _) in Names)
            snapshots[old_name] = await SnapshotAsync(connection, old_name);
        string sequences = await ScalarAsync(connection, "SELECT * FROM sys.sequences ORDER BY object_id FOR JSON PATH, INCLUDE_NULL_VALUES;");

        // Trùng tên phải thất bại trước khi thay đổi bất kỳ bảng nào.
        await ExecuteAsync(connection, "CREATE TABLE dbo.NhanVien (CollisionMarker int);");
        bool rejected = false;
        try { await ExecuteScriptAsync(connection, script); }
        catch (SqlException exception) when (exception.Number == 51200) { rejected = true; }
        Program.Assert(rejected, "Rename must reject a destination name collision.");
        foreach (var (old_name, _) in Names)
            Program.Assert(await SnapshotAsync(connection, old_name) == snapshots[old_name], "Collision must leave every original table intact.");
        await ExecuteAsync(connection, "DROP TABLE dbo.NhanVien;");

        // Chạy hai lần: dữ liệu, cột và liên kết phải giống nguyên bản ở cả hai lần.
        for (int run = 0; run < 2; run++)
        {
            await ExecuteScriptAsync(connection, script);
            foreach (var (old_name, new_name) in Names)
            {
                Program.Assert(await SnapshotAsync(connection, new_name) == snapshots[old_name],
                    $"Rename must preserve object ID, all values, columns and constraints for {old_name}.");
                Program.Assert(await ScalarAsync(connection, $"SELECT ISNULL(OBJECT_ID(N'dbo.{old_name}'), 0);") == "0",
                    "Old table names must no longer exist.");
            }
            Program.Assert(await ScalarAsync(connection, "SELECT * FROM sys.sequences ORDER BY object_id FOR JSON PATH, INCLUDE_NULL_VALUES;") == sequences,
                "Rename must not consume, rename or reset key sequences.");
        }
        Console.WriteLine("PASS: SQL table rename: 18 tables, exact data/schema, collision rollback and repeatability.");
    }

    private static async Task<(int Id, string Data, string Schema)> SnapshotAsync(SqlConnection connection, string table_name)
    {
        int id = int.Parse(await ScalarAsync(connection, $"SELECT OBJECT_ID(N'dbo.{table_name}', N'U');"));
        string data = await ScalarAsync(connection, $"SELECT * FROM dbo.[{table_name}] ORDER BY 1 FOR JSON PATH, INCLUDE_NULL_VALUES;");
        string schema = await ScalarAsync(connection, $"""
            SELECT
                (SELECT * FROM sys.columns WHERE object_id={id} ORDER BY column_id FOR JSON PATH, INCLUDE_NULL_VALUES) AS Columns,
                (SELECT * FROM sys.indexes WHERE object_id={id} ORDER BY index_id FOR JSON PATH, INCLUDE_NULL_VALUES) AS Indexes,
                (SELECT * FROM sys.index_columns WHERE object_id={id} ORDER BY index_id,index_column_id FOR JSON PATH, INCLUDE_NULL_VALUES) AS IndexColumns,
                (SELECT * FROM sys.foreign_keys WHERE parent_object_id={id} ORDER BY object_id FOR JSON PATH, INCLUDE_NULL_VALUES) AS ForeignKeys,
                (SELECT * FROM sys.foreign_key_columns WHERE parent_object_id={id} ORDER BY constraint_object_id,constraint_column_id FOR JSON PATH, INCLUDE_NULL_VALUES) AS ForeignKeyColumns,
                (SELECT object_id,name,definition,parent_column_id FROM sys.default_constraints WHERE parent_object_id={id} ORDER BY object_id FOR JSON PATH, INCLUDE_NULL_VALUES) AS Defaults,
                (SELECT object_id,name,definition,is_disabled,is_not_trusted FROM sys.check_constraints WHERE parent_object_id={id} ORDER BY object_id FOR JSON PATH, INCLUDE_NULL_VALUES) AS Checks,
                (SELECT class,major_id,minor_id,name,value FROM sys.extended_properties WHERE class=1 AND major_id={id} ORDER BY minor_id,name FOR JSON PATH, INCLUDE_NULL_VALUES) AS Properties
            FOR JSON PATH, INCLUDE_NULL_VALUES;
            """);
        return (id, data, schema);
    }

    private static async Task<string> ScalarAsync(SqlConnection connection, string sql)
    {
        using var command = new SqlCommand(sql, connection);
        // FOR JSON có thể trả nhiều mảnh khi bảng lớn.
        using var reader = await command.ExecuteReaderAsync();
        var result = new System.Text.StringBuilder();
        while (await reader.ReadAsync()) result.Append(Convert.ToString(reader.GetValue(0)));
        return result.ToString();
    }

    private static async Task ExecuteScriptAsync(SqlConnection connection, string script)
    {
        foreach (string batch in Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
            if (!string.IsNullOrWhiteSpace(batch)) await ExecuteAsync(connection, batch);
    }

    private static async Task ExecuteAsync(SqlConnection connection, string sql)
    {
        using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
