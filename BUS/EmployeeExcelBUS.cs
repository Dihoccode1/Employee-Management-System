using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using DAO;

namespace BUS;

/// <summary>Nghiệp vụ nhập/xuất hồ sơ nhân viên bằng tệp Excel .xls đúng các cột ERD đã chốt.</summary>
public sealed class EmployeeExcelBUS(
    EmployeeBUS employee_service,
    DepartmentBUS department_service,
    PositionBUS position_service)
{
    private static readonly string[] _date_formats =
    [
        "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "dd-MM-yyyy", "d-M-yyyy", "M/d/yyyy"
    ];

    private static readonly string[] _export_headers =
    [
        "EmployeeId",
        "LastName",
        "FirstName",
        "DateOfBirth",
        "Gender",
        "PhoneNumber",
        "Email",
        "DepartmentId",
        "PositionId",
        "HireDate",
        "CurrentBaseSalary",
        "Status",
        "Degree"
    ];

    public void ExportToXls(string file_path, ArrayList displayed_employees)
    {
        if (string.IsNullOrWhiteSpace(file_path))
            throw new ArgumentException("Đường dẫn tệp xuất Excel không hợp lệ.");

        ArgumentNullException.ThrowIfNull(displayed_employees);

        var rows = new List<IReadOnlyList<object?>> { _export_headers };
        foreach (object? instance in displayed_employees)
        {
            if (instance is not Employee emp)
                continue;

            emp.SynchronizeFullName();
            rows.Add(
            [
                emp.Id,
                emp.LastName,
                emp.FirstName,
                emp.DateOfBirth,
                emp.Gender,
                emp.PhoneNumber,
                emp.Email ?? string.Empty,
                emp.DepartmentId,
                emp.PositionId,
                emp.HireDate,
                emp.CurrentBaseSalary,
                emp.Status,
                emp.Degree ?? string.Empty
            ]);
        }

        XlsWorkbookCodec.WriteXls(file_path, "Employee", rows);
    }

    public async Task<EmployeeImportResult> ImportFromXlsAsync(string file_path, CancellationToken cancellation_token = default)
    {
        if (string.IsNullOrWhiteSpace(file_path) || !File.Exists(file_path))
            throw new ArgumentException("Không tìm thấy tệp Excel cần nhập.");

        List<List<string>> raw_rows = XlsWorkbookCodec.ReadXlsRows(file_path);
        var result = new EmployeeImportResult();
        if (raw_rows.Count <= 1)
        {
            result.Errors.Add("Tệp Excel không có dữ liệu nhân viên (cần ít nhất 1 dòng tiêu đề và 1 dòng dữ liệu).");
            return result;
        }

        Dictionary<string, int> column_map = BuildColumnIndexMap(raw_rows[0]);
        if (!column_map.ContainsKey("Id") || (!column_map.ContainsKey("FirstName") && !column_map.ContainsKey("FullName")))
        {
            result.Errors.Add("Dòng 1: Thiếu cột bắt buộc (mã nhân viên và họ/tên hoặc họ tên đầy đủ).");
            return result;
        }

        List<Employee> existing_employees = await employee_service.GetAllAsync(cancellation_token);
        var existing_ids = new HashSet<string>(existing_employees.Select(e => e.Id), StringComparer.OrdinalIgnoreCase);

        List<Department> departments = await department_service.GetAllAsync(cancellation_token);
        var dept_by_id = departments.ToDictionary(d => d.Id, StringComparer.OrdinalIgnoreCase);

        List<Position> positions = await position_service.GetAllAsync(cancellation_token);
        var pos_by_id = positions.ToDictionary(p => p.Id, StringComparer.OrdinalIgnoreCase);

        var file_ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var valid_items = new List<Employee>();

        for (int row_index = 1; row_index < raw_rows.Count; row_index++)
        {
            List<string> row = raw_rows[row_index];
            if (row.All(string.IsNullOrWhiteSpace))
                continue;

            int excel_row = row_index + 1;
            result.TotalRows++;

            string employee_id = ReadCell(row, column_map, "Id");
            if (!string.IsNullOrWhiteSpace(employee_id) && !existing_ids.Contains(employee_id))
            {
                result.Errors.Add($"Dòng {excel_row}: Mã nhân viên được tạo tự động. Hãy để trống ô mã khi nhập nhân viên mới.");
                continue;
            }
            if (employee_id.Length > 20)
            {
                result.Errors.Add($"Dòng {excel_row}: Mã nhân viên '{employee_id}' vượt quá 20 ký tự.");
                continue;
            }
            if (!string.IsNullOrWhiteSpace(employee_id) && !file_ids.Add(employee_id))
            {
                result.Errors.Add($"Dòng {excel_row}: Trùng mã nhân viên '{employee_id}' trong tệp Excel.");
                continue;
            }
            if (existing_ids.Contains(employee_id))
            {
                result.Errors.Add($"Dòng {excel_row}: Mã nhân viên '{employee_id}' đã tồn tại trong CSDL.");
                continue;
            }

            string last_name = ReadCell(row, column_map, "LastName");
            string first_name = ReadCell(row, column_map, "FirstName");
            string full_name = ReadCell(row, column_map, "FullName");
            if (string.IsNullOrWhiteSpace(last_name) && string.IsNullOrWhiteSpace(first_name) && string.IsNullOrWhiteSpace(full_name))
            {
                result.Errors.Add($"Dòng {excel_row}: Họ và tên nhân viên không được để trống.");
                continue;
            }

            string dob_raw = ReadCell(row, column_map, "DateOfBirth");
            if (!TryParseDate(dob_raw, new DateTime(2000, 1, 1), out DateTime date_of_birth))
            {
                result.Errors.Add($"Dòng {excel_row}: Ngày sinh '{dob_raw}' không đúng định dạng ngày (dd/MM/yyyy hoặc yyyy-MM-dd).");
                continue;
            }

            string hire_raw = ReadCell(row, column_map, "HireDate");
            if (!TryParseDate(hire_raw, DateTime.Today, out DateTime hire_date))
            {
                result.Errors.Add($"Dòng {excel_row}: Ngày vào làm '{hire_raw}' không đúng định dạng ngày (dd/MM/yyyy hoặc yyyy-MM-dd).");
                continue;
            }

            string salary_raw = ReadCell(row, column_map, "CurrentBaseSalary");
            decimal stream = 0m;
            if (!string.IsNullOrWhiteSpace(salary_raw) && (!TryParseDecimal(salary_raw, out stream) || stream < 0))
            {
                result.Errors.Add($"Dòng {excel_row}: Lương cơ bản hiện hành '{salary_raw}' không phải số hợp lệ >= 0.");
                continue;
            }

            string department_id = ReadCell(row, column_map, "DepartmentId");
            Department? matched_dept = null;
            if (!string.IsNullOrWhiteSpace(department_id) && !dept_by_id.TryGetValue(department_id, out matched_dept))
            {
                result.Errors.Add($"Dòng {excel_row}: Mã phòng ban '{department_id}' không tồn tại.");
                continue;
            }

            string position_id = ReadCell(row, column_map, "PositionId");
            Position? matched_pos = null;
            if (!string.IsNullOrWhiteSpace(position_id) && !pos_by_id.TryGetValue(position_id, out matched_pos))
            {
                result.Errors.Add($"Dòng {excel_row}: Mã chức vụ '{position_id}' không tồn tại.");
                continue;
            }

            string status = ReadCell(row, column_map, "Status");
            if (string.IsNullOrWhiteSpace(status))
                status = "Đang làm việc";

            string gender = ReadCell(row, column_map, "Gender");
            if (string.IsNullOrWhiteSpace(gender))
                gender = "Nam";

            string email = ReadCell(row, column_map, "Email");
            string phone = ReadCell(row, column_map, "PhoneNumber");
            string degree = ReadCell(row, column_map, "Degree");

            var emp = new Employee
            {
                Id = employee_id,
                LastName = last_name,
                FirstName = first_name,
                FullName = full_name,
                DateOfBirth = date_of_birth,
                Gender = gender,
                PhoneNumber = phone,
                Email = string.IsNullOrWhiteSpace(email) ? null : email,
                DepartmentId = matched_dept?.Id,
                DepartmentName = matched_dept?.Name ?? string.Empty,
                PositionId = matched_pos?.Id,
                PositionName = matched_pos?.Name ?? string.Empty,
                HireDate = hire_date,
                CurrentBaseSalary = stream,
                Status = status,
                IsActive = !status.Equals("Đã nghỉ việc", StringComparison.OrdinalIgnoreCase),
                Degree = string.IsNullOrWhiteSpace(degree) ? null : degree
            };
            emp.SynchronizeFullName();
            valid_items.Add(emp);
        }

        // Chỉ lưu xuống CSDL khi toàn bộ dòng dữ liệu hợp lệ để tránh nhập dở dang.
        if (result.HasErrors)
            return result;

        try
        {
            // BUS kiểm tra tất cả dòng; DAO dùng một giao dịch cho cả tep để không nhập dở dang.
            await employee_service.AddBatchAsync(valid_items, cancellation_token);
            result.ImportedCount = valid_items.Count;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            result.Errors.Add(exception.Message);
        }

        return result;
    }

    private static Dictionary<string, int> BuildColumnIndexMap(List<string> header_row)
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < header_row.Count; i++)
        {
            string normalized = header_row[i].Trim();
            string standard = normalized.ToLowerInvariant() switch
            {
                "employee_id" or "employeeid" or "nhan_vien_ma" or "manhanvien" or "ma" or "id" or "ma_nhan_vien" or "mã nhân viên" or "mã nv" => "Id",
                "lastname" or "ho" or "họ" => "LastName",
                "firstname" or "ten" or "tên" => "FirstName",
                "fullname" or "họ tên" or "họ và tên" => "FullName",
                "dateofbirth" or "ngay_sinh" or "ngày sinh" => "DateOfBirth",
                "gender" or "gioi_tinh" or "giới tính" => "Gender",
                "phonenumber" or "so_dien_thoai" or "số điện thoại" or "điện thoại" => "PhoneNumber",
                "email" => "Email",
                "department_id" or "phong_ban_ma" or "departmentid" or "ma_phong_ban" or "mã phòng ban" or "mã pb" => "DepartmentId",
                "position_id" or "chuc_vu_ma" or "positionid" or "ma_chuc_vu" or "mã chức vụ" or "mã cv" => "PositionId",
                "hiredate" or "ngay_vao_lam" or "ngày vào làm" => "HireDate",
                "currentbasesalary" or "luong_co_ban_hien_hanh" or "lương cơ bản hiện hành" or "lương cơ bản" => "CurrentBaseSalary",
                "status" or "trang_thai" or "trạng thái" => "Status",
                "degree" or "bang_cap" or "bằng cấp" => "Degree",
                _ => normalized
            };

            map.TryAdd(standard, i);
        }
        return map;
    }

    private static string ReadCell(List<string> row, Dictionary<string, int> column_map, string key)
    {
        if (!column_map.TryGetValue(key, out int col_index) || col_index < 0 || col_index >= row.Count)
            return string.Empty;
        return row[col_index].Trim();
    }

    private static bool TryParseDate(string origin, DateTime default_if_empty, out DateTime parsed)
    {
        if (string.IsNullOrWhiteSpace(origin))
        {
            parsed = default_if_empty;
            return true;
        }

        if (DateTime.TryParseExact(origin.Trim(), _date_formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
            return true;

        return DateTime.TryParse(origin.Trim(), CultureInfo.CurrentCulture, DateTimeStyles.None, out parsed);
    }

    private static bool TryParseDecimal(string origin, out decimal value)
    {
        string cleaned = origin.Trim().Replace(" ", string.Empty);
        return decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out value)
               || decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.CurrentCulture, out value);
    }
}
