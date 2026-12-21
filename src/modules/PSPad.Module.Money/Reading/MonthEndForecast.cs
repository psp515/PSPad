using PSPad.Module.Money.Budgets;
using PSPad.Module.Money.Entries;
using PSPad.Module.Money.Values;

namespace PSPad.Module.Money.Reading;

public sealed record MonthEndForecast(
    decimal IncomeSoFar,
    decimal ExpensesSoFar,
    decimal FixedIncomeDue,
    decimal FixedExpensesDue,
    int FixedDueCount,
    decimal UsualIncomeDue,
    decimal UsualExpensesDue,
    int RemainingDays,
    int SampledMonths)
{
    public decimal Income => IncomeSoFar + FixedIncomeDue + UsualIncomeDue;

    public decimal Expenses => ExpensesSoFar + FixedExpensesDue + UsualExpensesDue;

    public decimal Net => Income - Expenses;

    public static MonthEndForecast? For(
        IEnumerable<MoneyEntry> entries, IEnumerable<FixedCostDue> fixedCosts, YearMonth month, DateOnly today)
    {
        if (!month.Contains(today))
        {
            return null;
        }

        var all = entries.ToArray();
        var pace = MonthPace.For(all, month, today);
        if (pace.Usual.IsEmpty)
        {
            return null;
        }

        var recorded = all
            .Where(entry => !entry.Deleted && entry.FixedCostId is not null && month.Contains(entry.Date))
            .Select(entry => entry.FixedCostId!.Value)
            .ToHashSet();
        var due = fixedCosts
            .Where(item => !item.Cost.Deleted && month.Contains(item.Due) && !recorded.Contains(item.Cost.Id))
            .DistinctBy(item => item.Cost.Id)
            .Select(item => item.Cost)
            .ToArray();

        var variable = UsualMonth.For(all.Where(entry => entry.FixedCostId is null), month);
        var remaining = pace.DaysInMonth - pace.Day;

        return new MonthEndForecast(
            pace.Totals.Income,
            pace.Totals.Expenses,
            due.Where(cost => cost.Kind == CategoryKind.Income).Sum(cost => cost.Amount),
            due.Where(cost => cost.Kind == CategoryKind.Expense).Sum(cost => cost.Amount),
            due.Length,
            variable.IncomeStillExpected(pace.Totals, pace.Day).Sum(income => income.Average),
            Round(variable.Expenses * remaining / pace.DaysInMonth),
            remaining,
            pace.Usual.SampledMonths);
    }

    static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
