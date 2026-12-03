using DAO;
using static BUS.SalaryValidation;

namespace BUS;

public sealed class PenaltyRuleBUS(PenaltyRuleDAO dao)
{
    public Task<List<PenaltyRule>> GetAllAsync() => dao.GetAllAsync();
    public Task<string> GetNextIdPreviewAsync() => dao.GetNextIdPreviewAsync();
    public Task<string> SaveAsync(PenaltyRule item)
    {
        RecordId(item.Id);
        Number(item.PenaltyAmount, "Mức phạt", MaximumMoney);
        return dao.SaveAsync(item with
        {
            Name = CleanText(item.Name, "Tên quy định phạt", 100, true),
            Description = CleanText(item.Description, "Lý do / mô tả", 500)
        });
    }
    public Task DeleteAsync(string id) => dao.DeleteAsync(PositiveId(id, "quy định phạt"));
}
