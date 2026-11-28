using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using BUS.HumanResources.Departments;
using BUS.HumanResources.Employees;
using BUS.HumanResources.Positions;
using DTO.HumanResources.Departments;
using DTO.HumanResources.Employees;
using DTO.HumanResources.Positions;

namespace BUS.ImportExport;

// Chuyển hồ sơ giữa EmployeeForm.cs và file Excel qua XlsWorkbookCodec.cs.
// Ba service nhân sự cung cấp mã hiện có và lưu các hồ sơ đủ điều kiện.
public sealed class EmployeeExcelService
{
    private readonly EmployeeService _employeeService;
    private readonly DepartmentService _departmentService;
    private readonly PositionService _positionService;

    // TƯ DUY: Nhận ba service cần thiết để kiểm tra và nhập hồ sơ.
    public EmployeeExcelService(EmployeeService employee_service, DepartmentService department_service,
        PositionService position_service)
    {
        // Bước 1: Giữ các service để tải danh mục và lưu kết quả nhập.
        _employeeService = employee_service;
        _departmentService = department_service;
        _positionService = position_service;
    }
    private static readonly string[] _dateFormats =
    [
        "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "dd-MM-yyyy", "d-M-yyyy", "M/d/yyyy"
    ];

    private static readonly string[] _exportHeaders =
    [
        "EmployeeCode",
        "LastName",
        "FirstName",
        "DateOfBirth",
        "Gender",
        "PhoneNumber",
        "Email",
        "DepartmentCode",
        "PositionCode",
        "HireDate",
        "CurrentBaseSalary",
        "Status",
        "Degree"
    ];

    // TƯ DUY: Nhận đường dẫn và danh sách hiển thị để xuất ra Excel.
    public void ExportToXls(string file_path, ArrayList displayed_employees)
    {
        // Bước 1: Kiểm tra đường dẫn và nguồn dữ liệu trước khi tạo bảng.
        if (string.IsNullOrWhiteSpace(file_path))
            throw new ArgumentException("Đường dẫn tệp xuất Excel không hợp lệ.");

        ArgumentNullException.ThrowIfNull(displayed_employees);

        var rows = new List<IReadOnlyList<object?>> { _exportHeaders };
        foreach (object? obj in displayed_employees)
        {
            if (obj is not EmployeeDto employee)
                continue;

            rows.Add(BuildExportRow(employee));
        }

        XlsWorkbookCodec.WriteXls(file_path, "NhanVien", rows);
    }

    // TƯ DUY: Nhận một hồ sơ và trả về các giá trị theo đúng thứ tự cột xuất.
    private static object?[] BuildExportRow(EmployeeDto employee)
    {
        // Bước 1: Đồng bộ họ tên rồi chuyển các ô trống về chuỗi rỗng khi cần.
        employee.SynchronizeNameFields();
        return new object?[]
        {
            employee.EmployeeCode,
            employee.LastName,
            employee.FirstName,
            employee.DateOfBirth,
            employee.Gender,
            employee.PhoneNumber,
            employee.Email ?? string.Empty,
            employee.DepartmentCode,
            employee.PositionCode,
            employee.HireDate,
            employee.CurrentBaseSalary,
            employee.Status,
            employee.Degree ?? string.Empty
        };
    }

    // TƯ DUY: Nhận đường dẫn và yêu cầu hủy, trả về số dòng cùng lỗi nhập.
    public async Task<EmployeeImportResultDto> ImportFromXlsAsync(string file_path, CancellationToken cancellation_token = default)
    {
        // Bước 1: Chỉ bắt đầu khi đường dẫn dẫn tới một file có sẵn.
        if (string.IsNullOrWhiteSpace(file_path) || !File.Exists(file_path))
            throw new ArgumentException("Không tìm thấy tệp Excel cần nhập.");

        // Bước 2: Đọc file và kiểm tra dòng tiêu đề trước khi truy cập cơ sở dữ liệu.
        List<List<string>> rawRows = XlsWorkbookCodec.ReadXlsRows(file_path);
        var result = new EmployeeImportResultDto();
        Dictionary<string, int>? columnMap = ReadImportHeader(rawRows, result);
        if (columnMap == null)
        {
            return result;
        }

        // Bước 3: Kiểm tra tất cả các dòng trước khi gọi nghiệp vụ lưu.
        ImportLookup lookup = await LoadImportLookupAsync(cancellation_token);
        List<EmployeeDto> validEmployees = ReadEmployeeRows(rawRows, columnMap, result, lookup);
        if (result.HasErrors)
            return result;

        await SaveImportedEmployeesAsync(validEmployees, result, cancellation_token);
        return result;
    }

    // TƯ DUY: Nhận yêu cầu hủy và trả về các danh mục dùng để đối chiếu mã trong file.
    private async Task<ImportLookup> LoadImportLookupAsync(CancellationToken cancellationToken)
    {
        // Bước 1: Đọc mã nhân viên hiện có và so sánh mã không phân biệt hoa thường.
        var employees = await _employeeService.GetAllAsync(cancellationToken);
        ImportLookup lookup = new ImportLookup();
        foreach (EmployeeDto employee in employees)
        {
            lookup.ExistingCodes.Add(employee.EmployeeCode);
        }

        // Bước 2: Tải phòng ban rồi chức vụ theo thứ tự mà việc nhập đang sử dụng.
        var departments = await _departmentService.GetAllAsync(cancellationToken);
        lookup.Departments = departments.ToDictionary(department => department.Code, StringComparer.OrdinalIgnoreCase);
        var positions = await _positionService.GetAllAsync(cancellationToken);
        lookup.Positions = positions.ToDictionary(position => position.Code, StringComparer.OrdinalIgnoreCase);
        return lookup;
    }

    // TƯ DUY: Nhận các dòng Excel và danh mục, trả về hồ sơ hợp lệ và ghi nhận lỗi.
    private static List<EmployeeDto> ReadEmployeeRows(List<List<string>> rawRows,
        Dictionary<string, int> columnMap, EmployeeImportResultDto result, ImportLookup lookup)
    {
        // Bước 1: Bỏ dòng tiêu đề và các dòng trống, đếm các dòng được kiểm tra.
        List<EmployeeDto> employees = new List<EmployeeDto>();
        for (int rowIndex = 1; rowIndex < rawRows.Count; rowIndex++)
        {
            List<string> cells = rawRows[rowIndex];
            if (cells.All(string.IsNullOrWhiteSpace))
            {
                continue;
            }

            result.TotalRows++;
            ImportRow row = new ImportRow(cells, columnMap, result, rowIndex + 1);
            // Bước 2: Chỉ giữ hồ sơ vượt qua các quy tắc kiểm tra dòng.
            EmployeeDto? employee = ReadEmployeeRow(row, lookup);
            if (employee != null)
            {
                employees.Add(employee);
            }
        }
        return employees;
    }

    // TƯ DUY: Nhận một dòng và danh mục đối chiếu, trả về hồ sơ hoặc null khi dòng bị lỗi.
    private static EmployeeDto? ReadEmployeeRow(ImportRow row, ImportLookup lookup)
    {
        // Bước 1: Kiểm tra mã, tên và ngày trước khi đọc tiền lương hoặc liên kết.
        EmployeeDto employee = new EmployeeDto();
        if (!TryReadCode(row, lookup, out string employeeCode) ||
            !TryReadNames(row, employee) || !TryReadDates(row, employee))
        {
            return null;
        }
        employee.EmployeeCode = employeeCode;

        // Bước 2: Kiểm tra lương, phòng ban và chức vụ rồi điền các trường còn lại.
        if (!TryReadSalary(row, out decimal salary) ||
            !TryReadLinks(row, lookup, out DepartmentDto? department, out PositionDto? position))
        {
            return null;
        }
        employee.CurrentBaseSalary = salary;
        ApplyEmploymentLinks(employee, department, position);
        ApplyRemainingFields(row, employee);
        employee.SynchronizeNameFields();
        return employee;
    }

    // TƯ DUY: Nhận dòng và danh mục, trả về mã cùng kết quả kiểm tra bắt buộc và trùng lặp.
    private static bool TryReadCode(ImportRow row, ImportLookup lookup, out string employeeCode)
    {
        // Bước 1: Kiểm tra độ dài rồi ghi nhận mã trong file trước khi tra cơ sở dữ liệu.
        employeeCode = row.Read("EmployeeCode");
        if (string.IsNullOrWhiteSpace(employeeCode))
        {
            row.AddError($"Mã nhân viên không được để trống.");
            return false;
        }
        if (employeeCode.Length > 20)
        {
            row.AddError($"Mã nhân viên '{employeeCode}' vượt quá 20 ký tự.");
            return false;
        }
        if (!lookup.FileCodes.Add(employeeCode))
        {
            row.AddError($"Trùng mã nhân viên '{employeeCode}' trong tệp Excel.");
            return false;
        }
        if (lookup.ExistingCodes.Contains(employeeCode))
        {
            row.AddError($"Mã nhân viên '{employeeCode}' đã tồn tại trong CSDL.");
            return false;
        }
        return true;
    }

    // TƯ DUY: Đọc ba trường họ tên vào hồ sơ, trả về false khi cả ba trống.
    private static bool TryReadNames(ImportRow row, EmployeeDto employee)
    {
        // Bước 1: Yêu cầu ít nhất một trường họ tên có nội dung.
        string lastName = row.Read("LastName");
        string firstName = row.Read("FirstName");
        string fullName = row.Read("FullName");
        if (string.IsNullOrWhiteSpace(lastName) && string.IsNullOrWhiteSpace(firstName) && string.IsNullOrWhiteSpace(fullName))
        {
            row.AddError($"Họ và tên nhân viên không được để trống.");
            return false;
        }
        employee.LastName = lastName;
        employee.FirstName = firstName;
        employee.FullName = fullName;
        return true;
    }

    // TƯ DUY: Đọc ngày sinh và ngày vào làm, trả về false khi sai định dạng.
    private static bool TryReadDates(ImportRow row, EmployeeDto employee)
    {
        // Bước 1: Dùng giá trị mặc định riêng khi mỗi ô ngày bỏ trống.
        string birthDateText = row.Read("DateOfBirth");
        if (!TryParseDate(birthDateText, new DateTime(2000, 1, 1), out DateTime dateOfBirth))
        {
            row.AddError($"Ngày sinh '{birthDateText}' không đúng định dạng ngày (dd/MM/yyyy hoặc yyyy-MM-dd).");
            return false;
        }

        string hireDateText = row.Read("HireDate");
        if (!TryParseDate(hireDateText, DateTime.Today, out DateTime hireDate))
        {
            row.AddError($"Ngày vào làm '{hireDateText}' không đúng định dạng ngày (dd/MM/yyyy hoặc yyyy-MM-dd).");
            return false;
        }
        employee.DateOfBirth = dateOfBirth;
        employee.HireDate = hireDate;
        return true;
    }

    // TƯ DUY: Đọc lương từ dòng, trả về false nếu giá trị không đọc được hoặc âm.
    private static bool TryReadSalary(ImportRow row, out decimal salary)
    {
        // Bước 1: Ô trống tương ứng với 0, ô có nội dung phải là số không âm.
        string salaryText = row.Read("CurrentBaseSalary");
        salary = 0m;
        if (!string.IsNullOrWhiteSpace(salaryText) && (!TryParseDecimal(salaryText, out salary) || salary < 0))
        {
            row.AddError($"Lương cơ bản hiện hành '{salaryText}' không phải số hợp lệ >= 0.");
            return false;
        }
        return true;
    }

    // TƯ DUY: Tìm phòng ban và chức vụ theo mã trong dòng, báo lỗi nếu có mã không tồn tại.
    private static bool TryReadLinks(ImportRow row, ImportLookup lookup, out DepartmentDto? department,
        out PositionDto? position)
    {
        // Bước 1: Tra phòng ban trước rồi mới kiểm tra chức vụ.
        string departmentCode = row.Read("DepartmentCode");
        department = null;
        position = null;
        if (!string.IsNullOrWhiteSpace(departmentCode) && !lookup.Departments.TryGetValue(departmentCode, out department))
        {
            row.AddError($"Mã phòng ban '{departmentCode}' không tồn tại.");
            return false;
        }

        string positionCode = row.Read("PositionCode");
        if (!string.IsNullOrWhiteSpace(positionCode) && !lookup.Positions.TryGetValue(positionCode, out position))
        {
            row.AddError($"Mã chức vụ '{positionCode}' không tồn tại.");
            return false;
        }
        return true;
    }

    // TƯ DUY: Nhận hồ sơ và hai mục tra cứu, điền dữ liệu liên kết vào hồ sơ.
    private static void ApplyEmploymentLinks(EmployeeDto employee, DepartmentDto? department, PositionDto? position)
    {
        // Bước 1: Giữ cả khóa và nội dung hiển thị của phòng ban, chức vụ.
        employee.DepartmentId = department?.Id;
        employee.DepartmentCode = department?.Code ?? string.Empty;
        employee.DepartmentName = department?.Name ?? string.Empty;
        employee.PositionId = position?.Id;
        employee.PositionCode = position?.Code ?? string.Empty;
        employee.PositionName = position?.Name ?? string.Empty;
    }

    // TƯ DUY: Nhận dòng và hồ sơ, điền trạng thái và các thông tin liên hệ còn lại.
    private static void ApplyRemainingFields(ImportRow row, EmployeeDto employee)
    {
        // Bước 1: Điền trạng thái và giới tính mặc định cho ô trống.
        string status = row.Read("Status");
        if (string.IsNullOrWhiteSpace(status))
            status = "Đang làm việc";

        string gender = row.Read("Gender");
        if (string.IsNullOrWhiteSpace(gender))
            gender = "Nam";

        string email = row.Read("Email");
        string phone = row.Read("PhoneNumber");
        string degree = row.Read("Degree");

        // Bước 2: Cập nhật hồ sơ và đồng bộ cờ hoạt động theo trạng thái.
        employee.Gender = gender;
        employee.PhoneNumber = phone;
        employee.Email = string.IsNullOrWhiteSpace(email) ? null : email;
        employee.Status = status;
        employee.IsActive = !status.Equals("Đã nghỉ việc", StringComparison.OrdinalIgnoreCase);
        employee.Degree = string.IsNullOrWhiteSpace(degree) ? null : degree;
    }

    // TƯ DUY: Nhận danh sách đã kiểm tra, lưu từng hồ sơ và tăng bộ đếm sau khi lưu.
    private async Task SaveImportedEmployeesAsync(List<EmployeeDto> employees, EmployeeImportResultDto result,
        CancellationToken cancellationToken)
    {
        // Bước 1: Lưu theo thứ tự trong file để giữ nguyên cách xử lý và đếm dòng.
        foreach (EmployeeDto employee in employees)
        {
            await _employeeService.AddAsync(employee, cancellationToken);
            result.ImportedCount++;
        }
    }

    // TƯ DUY: Nhận dòng tiêu đề, trả về vị trí cột theo tên chuẩn.
    private static Dictionary<string, int> BuildColumnIndexMap(List<string> headerRow)
    {
        // Bước 1: Giữ vị trí xuất hiện đầu tiên của mỗi cột.
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < headerRow.Count; i++)
        {
            string normalized = headerRow[i].Trim();
            string canonical = NormalizeHeader(normalized);

            map.TryAdd(canonical, i);
        }
        return map;
    }

    // TƯ DUY: Nhận tên cột đã bỏ khoảng trắng, trả về tên cột chuẩn của phần nhập.
    private static string NormalizeHeader(string normalized)
    {
        // Bước 1: Quy các cách viết được chấp nhận về cùng tên chuẩn.
        return normalized.ToLowerInvariant() switch
        {
            "employeecode" or "ma_nhan_vien" or "mã nhân viên" or "mã nv" => "EmployeeCode",
            "lastname" or "ho" or "họ" => "LastName",
            "firstname" or "ten" or "tên" => "FirstName",
            "fullname" or "họ tên" or "họ và tên" => "FullName",
            "dateofbirth" or "ngay_sinh" or "ngày sinh" => "DateOfBirth",
            "gender" or "gioi_tinh" or "giới tính" => "Gender",
            "phonenumber" or "so_dien_thoai" or "số điện thoại" or "điện thoại" => "PhoneNumber",
            "email" => "Email",
            "departmentcode" or "ma_phong_ban" or "mã phòng ban" or "mã pb" => "DepartmentCode",
            "positioncode" or "ma_chuc_vu" or "mã chức vụ" or "mã cv" => "PositionCode",
            "hiredate" or "ngay_vao_lam" or "ngày vào làm" => "HireDate",
            "currentbasesalary" or "luong_co_ban_hien_hanh" or "lương cơ bản hiện hành" or "lương cơ bản" => "CurrentBaseSalary",
            "status" or "trang_thai" or "trạng thái" => "Status",
            "degree" or "bang_cap" or "bằng cấp" => "Degree",
            _ => normalized
        };
    }

    // TƯ DUY: Nhận dòng, bảng vị trí và tên cột, trả về nội dung đã cắt khoảng trắng.
    private static string ReadCell(List<string> row, Dictionary<string, int> columnMap, string key)
    {
        // Bước 1: Kiểm tra chỉ số nằm trong dòng vì file có thể thiếu ô.
        if (!columnMap.TryGetValue(key, out int columnIndex) || columnIndex < 0 || columnIndex >= row.Count)
            return string.Empty;
        return row[columnIndex].Trim();
    }

    // TƯ DUY: Nhận nội dung ngày và mặc định, trả về kết quả đọc cùng ngày đã đọc.
    private static bool TryParseDate(string raw, DateTime defaultWhenEmpty, out DateTime parsed)
    {
        // Bước 1: Dùng ngày mặc định nếu ô trống, nếu có dữ liệu thì thử các mẫu ngày.
        if (string.IsNullOrWhiteSpace(raw))
        {
            parsed = defaultWhenEmpty;
            return true;
        }

        if (DateTime.TryParseExact(raw.Trim(), _dateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
            return true;

        return DateTime.TryParse(raw.Trim(), CultureInfo.CurrentCulture, DateTimeStyles.None, out parsed);
    }

    // TƯ DUY: Nhận chuỗi số, trả về kết quả đọc và giá trị số.
    private static bool TryParseDecimal(string raw, out decimal value)
    {
        // Bước 1: Bỏ dấu cách và thử cách đọc chuẩn trước cách đọc theo máy người dùng.
        string cleaned = raw.Trim().Replace(" ", string.Empty);
        return decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out value)
               || decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.CurrentCulture, out value);
    }

    // Giữ các mã để những hàm kiểm tra dòng dùng chung trong một lần nhập.
    private sealed class ImportLookup
    {
        public HashSet<string> ExistingCodes { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> FileCodes { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, DepartmentDto> Departments { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, PositionDto> Positions { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    // Giữ các ô và số dòng để hàm nhập đọc cột và báo lỗi đúng vị trí.
    private sealed class ImportRow
    {
        private readonly List<string> _cells;
        private readonly Dictionary<string, int> _columnMap;
        private readonly EmployeeImportResultDto _result;
        private readonly int _rowNumber;

        // TƯ DUY: Nhận dữ liệu dòng, tên cột, kết quả và số dòng để tạo đối tượng đọc Excel.
        public ImportRow(List<string> cells, Dictionary<string, int> columnMap,
            EmployeeImportResultDto result, int rowNumber)
        {
            // Bước 1: Giữ dữ liệu và đích ghi lỗi cho các lần đọc sau.
            _cells = cells;
            _columnMap = columnMap;
            _result = result;
            _rowNumber = rowNumber;
        }

        // TƯ DUY: Nhận tên cột và trả về nội dung ô hoặc chuỗi rỗng nếu thiếu cột.
        public string Read(string columnName)
        {
            // Bước 1: Dò vị trí cột theo tiêu đề trước khi lấy dữ liệu.
            return ReadCell(_cells, _columnMap, columnName);
        }

        // TƯ DUY: Nhận lý do lỗi và ghi vào kết quả nhập kèm số dòng.
        public void AddError(string message)
        {
            // Bước 1: Thêm tiền tố số dòng để người dùng tìm được ô cần sửa.
            _result.Errors.Add($"Dòng {_rowNumber}: {message}");
        }
    }

    // TƯ DUY: Nhận nội dung file và trả về bảng cột, hoặc null khi lỗi tiêu đề.
    private static Dictionary<string, int>? ReadImportHeader(List<List<string>> rawRows, EmployeeImportResultDto result)
    {
        // Bước 1: Ghi lỗi nếu thiếu dòng dữ liệu hoặc cột bắt buộc.
        if (rawRows.Count <= 1)
        {
            result.Errors.Add("Tệp Excel không có dữ liệu nhân viên (cần ít nhất 1 dòng tiêu đề và 1 dòng dữ liệu).");
            return null;
        }

        Dictionary<string, int> columnMap = BuildColumnIndexMap(rawRows[0]);
        if (!columnMap.ContainsKey("EmployeeCode") || (!columnMap.ContainsKey("FirstName") && !columnMap.ContainsKey("FullName")))
        {
            result.Errors.Add("Dòng 1: Thiếu cột bắt buộc (EmployeeCode, LastName/FirstName hoặc FullName).");
            return null;
        }
        return columnMap;
    }

}
