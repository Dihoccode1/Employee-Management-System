using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DAO;

namespace BUS;

public sealed class PositionService(PositionDao dao)
{
    public Task<List<Position>> GetAllAsync(CancellationToken cancellation_token = default)
        => dao.GetAllAsync(cancellation_token);

    public Task<string> GetNextIdPreviewAsync(CancellationToken cancellation_token = default)
        => dao.GetNextIdPreviewAsync(cancellation_token);

    // Khoảng phụ cấp là một tiêu chí hoàn chỉnh để kết hợp OR vẫn giữ đúng hai cận.
    public ArrayList SearchFiltered(ArrayList source, PositionSearchFilter filter)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(filter);
        if (filter.AllowanceFrom < 0 || filter.AllowanceTo < 0)
            throw new ArgumentException("Phụ cấp cần tìm phải lớn hơn hoặc bằng 0.");
        if (filter.AllowanceFrom > filter.AllowanceTo)
            throw new ArgumentException("Phụ cấp từ không được lớn hơn Phụ cấp đến.");
        var criteria = new List<Func<Position, bool>>();
        string code = filter.Code.Trim();
        string name = filter.Name.Trim();
        string description = filter.Description.Trim();
        if (code.Length > 0) criteria.Add(item => item.Id.Contains(code, StringComparison.OrdinalIgnoreCase));
        if (name.Length > 0) criteria.Add(item => item.Name.Contains(name, StringComparison.OrdinalIgnoreCase));
        if (description.Length > 0) criteria.Add(item => item.Description.Contains(description, StringComparison.OrdinalIgnoreCase));
        if (filter.AllowanceFrom.HasValue || filter.AllowanceTo.HasValue)
            criteria.Add(item => (!filter.AllowanceFrom.HasValue || item.AllowanceAmount >= filter.AllowanceFrom.Value)
                && (!filter.AllowanceTo.HasValue || item.AllowanceAmount <= filter.AllowanceTo.Value));
        if (criteria.Count == 0 && filter.ExcludeMatches)
            throw new ArgumentException("Nhập ít nhất một thông tin trước khi chọn Loại trừ kết quả khớp.");
        var result = new ArrayList();
        foreach (object? obj in source)
        {
            if (obj is not Position position) continue;
            bool matched = criteria.Count == 0 || (filter.MatchAny ? criteria.Any(test => test(position)) : criteria.All(test => test(position)));
            if (filter.ExcludeMatches ? !matched : matched) result.Add(position);
        }
        return result;
    }

    public async Task<string> AddAsync(Position item, CancellationToken cancellation_token = default)
    {
        ValidateAndNormalize(item);

        await dao.InsertAsync(item, cancellation_token);
        return item.Id;
    }

    public async Task<string> UpdateAsync(Position item, CancellationToken cancellation_token = default)
    {
        ValidateAndNormalize(item);
        if (!await dao.ExistsAsync(item.Id, cancellation_token))
            throw new InvalidOperationException($"Không tìm thấy chức vụ '{item.Id}' để cập nhật.");

        await dao.UpdateAsync(item, cancellation_token);
        return item.Id;
    }

    public Task<string> SaveAsync(Position item, bool is_edit_mode = false, CancellationToken cancellation_token = default)
        => is_edit_mode ? UpdateAsync(item, cancellation_token) : AddAsync(item, cancellation_token);

    public Task DeleteAsync(string code, CancellationToken cancellation_token = default)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Vui lòng chọn mã chức vụ cần xóa.");
        return dao.DeleteAsync(code.Trim(), cancellation_token);
    }

    public ArrayList Search(ArrayList source, string? term)
    {
        var result = new ArrayList();
        string keyword = term?.Trim() ?? string.Empty;
        foreach (object? obj in source)
        {
            if (obj is not Position item)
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

    private static void ValidateAndNormalize(Position item)
    {
        ArgumentNullException.ThrowIfNull(item);
        item.Name = item.Name?.Trim() ?? string.Empty;
        item.Description = item.Description?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(item.Name) || item.Name.Length > 100)
            throw new ArgumentException("Tên chức vụ bắt buộc và tối đa 100 ký tự.");
        if (item.Description.Length > 500)
            throw new ArgumentException("Mô tả chức vụ tối đa 500 ký tự.");
        if (item.AllowanceAmount < 0 || item.AllowanceAmount != decimal.Round(item.AllowanceAmount, 2))
            throw new ArgumentException("Phụ cấp chức vụ phải lớn hơn hoặc bằng 0 và tối đa 2 chữ số thập phân.");
    }
}
