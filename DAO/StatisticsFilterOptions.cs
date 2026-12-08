namespace DAO;

public sealed class StatisticsFilterOptions
{
    public List<LookupItem> Departments { get; init; } = [];
    public List<LookupItem> Employees { get; init; } = [];
    public List<LookupItem> Managers { get; init; } = [];
    public List<LookupItem> Positions { get; init; } = [];
    public List<string> Statuses { get; init; } = [];
}
