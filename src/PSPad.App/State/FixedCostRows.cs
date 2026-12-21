using PSPad.Module.Money.Budgets;
using PSPad.Module.Money.Entries;
using PSPad.Module.Money.FixedCosts;
using PSPad.Module.Money.Reading;
using PSPad.Module.Money.Values;
using PSPad.Module.Tasks.Areas;
using PSPad.Module.Tasks.Lists;
using PSPad.Module.Tasks.Tasks;

namespace PSPad.App.State;

public sealed record FixedCostRows(IReadOnlyList<FixedCostRow> Expenses, IReadOnlyList<FixedCostRow> Income)
{
    public static readonly FixedCostRows None = new([], []);

    public int Count => Expenses.Count + Income.Count;

    public decimal MonthlyExpenses => Expenses.Sum(row => row.Cost.Amount);

    public decimal MonthlyIncome => Income.Sum(row => row.Cost.Amount);

    public decimal Net => MonthlyIncome - MonthlyExpenses;

    public IReadOnlyList<FixedCostDue> Dues =>
    [
        .. Expenses.Concat(Income)
            .Where(row => row.Due is not null)
            .Select(row => new FixedCostDue(row.Cost, row.Due!.Value))
    ];

    public int RecordedCount => Expenses.Concat(Income).Count(row => row.Recorded is not null);

    public static FixedCostRows For(
        Guid budgetId,
        IReadOnlyList<FixedCost> costs,
        IReadOnlyList<MoneyEntry> entries,
        IReadOnlyList<TodoTask> tasks,
        IReadOnlyList<TaskList> lists,
        IReadOnlyList<Area> areas,
        DateOnly today)
    {
        var month = YearMonth.Of(today);
        var liveLists = lists.Where(list => !list.Deleted).ToDictionary(list => list.Id);
        var areaNames = areas.Where(area => !area.Deleted).ToDictionary(area => area.Id, area => area.Name);
        var liveTasks = tasks.Where(task => !task.Deleted && liveLists.ContainsKey(task.ListId)).ToDictionary(task => task.Id);
        var recorded = entries
            .Where(entry => !entry.Deleted && entry.FixedCostId is not null && month.Contains(entry.Date))
            .GroupBy(entry => entry.FixedCostId!.Value)
            .ToDictionary(group => group.Key, group => group.Max(entry => entry.Date));

        var rows = costs
            .Where(cost => !cost.Deleted && cost.BudgetId == budgetId)
            .OrderBy(cost => cost.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(cost =>
            {
                var task = liveTasks.GetValueOrDefault(cost.TaskId);
                var path = task is null ? null : PathOf(liveLists[task.ListId], areaNames);
                DateOnly? day = recorded.TryGetValue(cost.Id, out var on) ? on : null;
                return new FixedCostRow(cost, task, path, day, task is null || day is not null ? null : NextDue(task, today));
            })
            .ToList();

        return new FixedCostRows(
            [.. rows.Where(row => row.Cost.Kind == CategoryKind.Expense)],
            [.. rows.Where(row => row.Cost.Kind == CategoryKind.Income)]);
    }

    public static string PathOf(TaskList list, IReadOnlyDictionary<Guid, string> areaNames) =>
        areaNames.TryGetValue(list.AreaId, out var area) ? $"{area} › {list.Name}" : list.Name;

    public static DateOnly? NextDue(TodoTask task, DateOnly today)
    {
        if (!task.IsRecurring)
        {
            return task.CompletedAt is null ? task.DueOn : null;
        }

        for (var day = today; day <= today.AddYears(1); day = day.AddDays(1))
        {
            if (task.OpenOn(day))
            {
                return day;
            }
        }

        return null;
    }
}
