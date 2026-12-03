using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DAO;

namespace BUS;

public sealed class DepartmentBUS(DepartmentDAO dao)
{
    public Task<List<Department>> GetAllAsync(CancellationToken cancellation_token = default)
        => dao.GetAllAsync(cancellation_token);

    public Task<string> GetNextIdPreviewAsync(CancellationToken cancellation_token = default)
        => dao.GetNextIdPreviewAsync(cancellation_token);

    // Lọc ArrayList theo các ô riêng, hỗ trợ AND/OR và loại trừ toàn bộ kết quả khớp (NOT).
    public ArrayList SearchFiltered(ArrayList source, DepartmentSearchFilter filter)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(filter);
        var criteria = new List<Func<Department, bool>>();
        string id = filter.Id.Trim();
        string name = filter.Name.Trim();
        string description = filter.Description.Trim();
        if (id.Length > 0) criteria.Add(item => item.Id.Contains(id, StringComparison.OrdinalIgnoreCase));
        if (name.Length > 0) criteria.Add(item => item.Name.Contains(name, StringComparison.OrdinalIgnoreCase));
        if (description.Length > 0) criteria.Add(item => item.Description.Contains(description, StringComparison.OrdinalIgnoreCase));
        if (criteria.Count == 0 && filter.ExcludeMatches)
            throw new ArgumentException("Nhập ít nhất một thông tin trước khi chọn Loại trừ kết quả khớp.");
        var result = new ArrayList();
        foreach (object? instance in source)
        {
            if (instance is not Department department) continue;
            bool matched = criteria.Count == 0 || (filter.MatchAny ? criteria.Any(test => test(department)) : criteria.All(test => test(department)));
            if (filter.ExcludeMatches ? !matched : matched) result.Add(department);
        }
        return result;
    }

    public async Task<string> AddAsync(Department item, CancellationToken cancellation_token = default)
    {
        ValidateAndNormalize(item);

        await dao.AddAsync(item, cancellation_token);
        return item.Id;
    }

    public async Task<string> UpdateAsync(Department item, CancellationToken cancellation_token = default)
    {
        ValidateAndNormalize(item);
        if (!await dao.ExistsAsync(item.Id, cancellation_token))
            throw new InvalidOperationException($"Không tìm thấy phòng ban '{item.Id}' để cập nhật.");

        await dao.UpdateAsync(item, cancellation_token);
        return item.Id;
    }

    public Task<string> SaveAsync(Department item, bool is_edit_mode = false, CancellationToken cancellation_token = default)
        => is_edit_mode ? UpdateAsync(item, cancellation_token) : AddAsync(item, cancellation_token);

    public Task DeleteAsync(string id, CancellationToken cancellation_token = default)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Vui lòng chọn mã phòng ban cần xóa.");
        return dao.DeleteAsync(id.Trim(), cancellation_token);
    }

    public ArrayList Search(ArrayList source, string? term)
    {
        var result = new ArrayList();
        string keyword = term?.Trim() ?? string.Empty;
        foreach (object? instance in source)
        {
            if (instance is not Department item)
                continue;

            if (keyword.Length == 0
                || item.Id.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || item.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || item.Description.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                result.Add(item);
            }
        }
        return result;
    }

    private static void ValidateAndNormalize(Department item)
    {
        ArgumentNullException.ThrowIfNull(item);
        item.Name = item.Name?.Trim() ?? string.Empty;
        item.Description = item.Description?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(item.Name) || item.Name.Length > 100)
            throw new ArgumentException("Tên phòng ban bắt buộc và tối đa 100 ký tự.");
        if (item.Description.Length > 500)
            throw new ArgumentException("Mô tả phòng ban tối đa 500 ký tự.");
    }
}
