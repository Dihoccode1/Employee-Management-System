using System.Collections;
using System.Runtime.InteropServices.Marshalling;
using DAO.ProjectManagement.Assignments;
using DTO.ProjectManagement.Assignments;

namespace BUS.ProjectManagement.Assignments;

// Kiểm tra dữ liệu phân công rồi chuyển thao tác cho DAO.
public sealed class AssignmentService
{
   private readonly IAssignmentDao _dao;
   public AssignmentService(IAssignmentDao dao)
   {
      _dao = dao;
   }
   public Task<List<AssignmentDto>> GetAllSync()
   {
      return _dao.GetAllAsync();
   }
   public async Task<int> SaveAsync(AssignmentDto item)
    {
        ArgumentNullException.ThrowIfNull(item);
        ProjectValidation.RecordId(item.Id);
        item.Status= ProjectValidation.RequiredText(item.Status, "trạng thái",50);
        ProjectValidation.PositiveId(item.TaskId, "công việc");
        ProjectValidation.PositiveId(item.EmployeeId, "nhân viên");
        item.Notes=ProjectValidation.OptionalText(item.Notes, "ghi chú", 500);
        ProjectValidation.Number(item.CompletionPercentage, "tien do",100);
        ProjectValidation.Number(item.ContributionScore, "điểm đóng góp",100);
       
        if (item.Id == 0)
            return await _dao.InsertAsync(item);
        await _dao.UpdateAsync(item);
        return item.Id;
    }
    public Task DeleteAsync(int id)
    {
        ProjectValidation.RecordId(id);
        return _dao.DeleteAsync(id);
    }
    // xét string.conains với StringComparison.OrdinalIgnoreCase
    public List<AssignmentDto> Search(ArrayList source , string keyword)
    {
        keyword= keyword.Trim();
        var result = new List<AssignmentDto>();
        foreach (AssignmentDto item in source)
        {
            if(item.Id.ToString().Contains(keyword, StringComparison.OrdinalIgnoreCase)||
               item.Status.Contains(keyword, StringComparison.OrdinalIgnoreCase)||
               item.Notes.Contains(keyword, StringComparison.OrdinalIgnoreCase)||
               item.TaskId.ToString().Contains(keyword, StringComparison.OrdinalIgnoreCase)||
               item.EmployeeId.ToString().Contains(keyword, StringComparison.OrdinalIgnoreCase)||
               item.CompletionPercentage.ToString().Contains(keyword, StringComparison.OrdinalIgnoreCase)||
               item.ContributionScore.ToString().Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                result.Add(item);
            }
        }
        return result;
    }
    
    
}
