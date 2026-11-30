using DAO.ProjectManagement;
using DTO.ProjectManagement;

namespace BUS.ProjectManagement;

// Nhận yêu cầu tra cứu từ màn hình và chuyển cho DAO.
public sealed class ProjectLookupService
{
    private readonly ProjectLookupDao _dao;

    public ProjectLookupService(ProjectLookupDao dao)
    {
        _dao = dao;
    }

    public Task<List<LookupDto>> GetDepartmentsAsync()
    {
        return _dao.GetDepartmentsAsync();
    }

    public Task<List<LookupDto>> GetEmployeesAsync()
    {
        return _dao.GetEmployeesAsync();
    }
}
