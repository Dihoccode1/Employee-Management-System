using System.Data;
using System.Text.RegularExpressions;
using BUS;
using DAO;
using Microsoft.Data.SqlClient;

namespace HumanResourceManagement.Tests;

// Chỉ được gọi với database GUID do KiemThuTichHopSQL tạo và tự xóa.
internal static class EmployeeContractCases
{
    public static async Task RunAsync(string connection_string, string origin)
    {
        var emp = ServiceFactory.CreateEmployeeService(connection_string);
        Employee CreateEmployee(string name, decimal stream = 8000000) => new()
        {
            LastName = "Kiểm thử hợp đồng", FirstName = name, DateOfBirth = new(1990, 1, 1),
            HireDate = new(2026, 2, 3), CurrentBaseSalary = stream, PhoneNumber = "0909876543"
        };
        var item = CreateEmployee("Thêm một");
        await emp.AddAsync(item);
        await VerifyContractsAsync(connection_string, item.Id, item.HireDate, 8000000);
        item.CurrentBaseSalary = 9000000;
        await emp.UpdateAsync(item);
        await VerifyContractsAsync(connection_string, item.Id, item.HireDate, 8000000);

        Employee[] batch = [CreateEmployee("Lô một"), CreateEmployee("Lô hai", 8100000)];
        await emp.AddBatchAsync(batch);
        foreach (var employee in batch)
            await VerifyContractsAsync(connection_string, employee.Id, employee.HireDate, employee.CurrentBaseSalary);

        long employee_count = await CountAsync(connection_string, "SELECT COUNT_BIG(*) FROM dbo.Employees;");
        long contract_count = await CountAsync(connection_string, "SELECT COUNT_BIG(*) FROM dbo.Contracts;");
        await ExecuteAsync(connection_string,
            "ALTER TABLE dbo.Contracts ADD CONSTRAINT CK_KiemThu_LoiTaoHopDong CHECK (BaseSalary<>9876543.21);");
        try
        {
            var first_error = CreateEmployee("Lỗi hợp đồng", 9876543.21m);
            await Program.Reject<InvalidOperationException>(() => emp.AddAsync(first_error));
            Employee[] invalid_batch = [CreateEmployee("Đầu lô hợp lệ"), CreateEmployee("Cuối lô lỗi", 9876543.21m)];
            await Program.Reject<InvalidOperationException>(() => emp.AddBatchAsync(invalid_batch));
            Program.Assert(first_error.Id == "" && invalid_batch.All(employee => employee.Id == "")
                && await CountAsync(connection_string, "SELECT COUNT_BIG(*) FROM dbo.Employees;") == employee_count
                && await CountAsync(connection_string, "SELECT COUNT_BIG(*) FROM dbo.Contracts;") == contract_count,
                "Tạo hợp đồng lỗi rollback cả nhân viên/hợp đồng trong thao tác đơn và toàn bộ lô.");
        }
        finally
        {
            await ExecuteAsync(connection_string, "ALTER TABLE dbo.Contracts DROP CONSTRAINT CK_KiemThu_LoiTaoHopDong;");
        }

        await Program.Reject<InvalidOperationException>(() => emp.DeleteAsync(item.Id));
        await DeleteAsync(connection_string, item.Id);
        long missing_count = await CountAsync(connection_string,
            "SELECT COUNT_BIG(*) FROM dbo.Employees e WHERE NOT EXISTS(SELECT 1 FROM dbo.Contracts c WHERE c.Employee_ID=e.Employee_ID);");
        long before_backfill = await CountAsync(connection_string, "SELECT COUNT_BIG(*) FROM dbo.Contracts;");
        string script = await File.ReadAllTextAsync(Path.Combine(origin, "database", "13_EmployeeContractBackfill.sql"));
        string database_name = new SqlConnectionStringBuilder(connection_string).InitialCatalog;
        script = script.Replace("HumanResourceManagement", database_name);
        for (int attempt = 0; attempt < 2; attempt++)
        {
            foreach (string command in Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
                if (!string.IsNullOrWhiteSpace(command)) await ExecuteAsync(connection_string, command);
            Program.Assert(await CountAsync(connection_string, "SELECT COUNT_BIG(*) FROM dbo.Contracts;") == before_backfill + missing_count,
                "Script bổ sung đủ hợp đồng còn thiếu, chạy lại không sinh trùng.");
        }
        await VerifyContractsAsync(connection_string, item.Id, item.HireDate, 9000000);
        foreach (var employee in batch.Append(item))
        {
            await DeleteAsync(connection_string, employee.Id);
            await emp.DeleteAsync(employee.Id);
        }
        Console.WriteLine("PASS SQL: tự tạo hợp đồng, nhập lô, không tạo lại khi sửa, rollback khi lỗi và bổ sung không trùng.");
    }

    public static async Task VerifyContractsAsync(string connection_string, string id, DateTime date, decimal stream)
    {
        using var connection = new SqlConnection(connection_string);
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Contract_ID,StartDate,EndDate,BaseSalary,ContractType,Status FROM dbo.Contracts WHERE Employee_ID=@Id;";
        command.Parameters.Add("@Id", SqlDbType.VarChar, 25).Value = id;
        using var doc = await command.ExecuteReaderAsync();
        Program.Assert(await doc.ReadAsync() && doc.GetString(0).StartsWith("HD") && doc.GetDateTime(1) == date.Date
            && doc.IsDBNull(2) && doc.GetDecimal(3) == stream && doc.GetString(4) == "Không xác định thời hạn"
            && doc.GetString(5) == "Còn hiệu lực" && !await doc.ReadAsync(),
            "Nhân viên có đúng một hợp đồng, đúng mã liên kết, ngày vào làm, lương và loại hợp đồng.");
    }

    // Dọn dữ liệu do kiểm thử tạo; không gọi trên database người dùng.
    public static async Task DeleteAsync(string connection_string, params string[] codes)
    {
        using var connection = new SqlConnection(connection_string);
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE dbo.Contracts WHERE Employee_ID=@Id;";
        var args = command.Parameters.Add("@Id", SqlDbType.VarChar, 25);
        foreach (string id in codes)
        {
            args.Value = id;
            await command.ExecuteNonQueryAsync();
        }
    }

    private static async Task<long> CountAsync(string connection_string, string sql)
    {
        using var connection = new SqlConnection(connection_string);
        await connection.OpenAsync();
        using var command = new SqlCommand(sql, connection);
        return Convert.ToInt64(await command.ExecuteScalarAsync());
    }

    private static async Task ExecuteAsync(string connection_string, string sql)
    {
        using var connection = new SqlConnection(connection_string);
        await connection.OpenAsync();
        using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
