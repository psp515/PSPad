using PSPad.App.State;
using PSPad.Module.Money;
using PSPad.Module.Money.Budgets;
using PSPad.Module.Money.Entries;
using PSPad.Module.Money.FixedCosts;
using PSPad.Module.Tasks.Areas;
using PSPad.Module.Tasks.Lists;
using PSPad.Module.Tasks.Recurrence;
using PSPad.Module.Tasks.Tasks;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State;

[UnitTest]
public class FixedCostRowsTests
{
    static readonly DateOnly Today = new(2026, 12, 15);
    static readonly Budget Household = MoneyEntries.ABudget("Household");
    static readonly Guid User = Household.UserId;
    static readonly Area Home = NewArea("Home");
    static readonly TaskList Bills = NewList(Home.Id, "Bills");

    static Area NewArea(string name)
    {
        var area = new Area();
        area.ApplyAll(Area.Decide(null, new CreateArea(Guid.NewGuid(), User, Guid.NewGuid(), name, 0), DateTimeOffset.UnixEpoch));
        return area;
    }

    static TaskList NewList(Guid areaId, string name)
    {
        var list = new TaskList();
        list.ApplyAll(TaskList.Decide(null, new CreateTaskList(Guid.NewGuid(), User, Guid.NewGuid(), areaId, name),
            DateTimeOffset.UnixEpoch));
        return list;
    }

    static TodoTask NewTask(string name, Guid? listId = null)
    {
        var task = new TodoTask();
        task.ApplyAll(TodoTask.Decide(null, new CreateTask(Guid.NewGuid(), User, Guid.NewGuid(), listId ?? Bills.Id, name),
            DateTimeOffset.UnixEpoch));
        return task;
    }

    static TodoTask Monthly(string name, int day)
    {
        var task = NewTask(name);
        task.ApplyAll(TodoTask.Decide(task, new SetTaskRecurrence(Guid.NewGuid(), User, task.Id,
            RecurrenceRule.MonthlyOnDay(new DateOnly(2026, 1, 1), day)), DateTimeOffset.UnixEpoch));
        return task;
    }

    static TodoTask Due(string name, DateOnly day)
    {
        var task = NewTask(name);
        task.ApplyAll(TodoTask.Decide(task, new SetTaskDueDate(Guid.NewGuid(), User, task.Id, day), DateTimeOffset.UnixEpoch));
        return task;
    }

    static FixedCost Cost(TodoTask task, string name, decimal amount, CategoryKind kind = CategoryKind.Expense,
        Guid? budgetId = null)
    {
        var cost = new FixedCost();
        cost.ApplyAll([new FixedCostCreated(FixedCost.IdFor(task.Id), User, DateTimeOffset.UnixEpoch,
            budgetId ?? Household.Id, task.Id, kind, name, "Home", amount)]);
        return cost;
    }

    static MoneyEntry Accrued(FixedCost cost, DateOnly day)
    {
        var entry = new MoneyEntry();
        entry.ApplyAll([new ExpenseRecorded(Guid.NewGuid(), User, DateTimeOffset.UnixEpoch, Household.Id, cost.Name,
            cost.Category, new Money(cost.Amount, "PLN", 1m, day), day, null) { FixedCostId = cost.Id }]);
        return entry;
    }

    static FixedCostRows Rows(IReadOnlyList<FixedCost> costs, IReadOnlyList<TodoTask> tasks,
        IReadOnlyList<MoneyEntry>? entries = null) =>
        FixedCostRows.For(Household.Id, costs, entries ?? [], tasks, [Bills], [Home], Today);

    [Fact]
    public void Costs_split_into_expenses_and_income_sorted_by_name_with_monthly_sums()
    {
        var rent = Monthly("Pay the rent", 10);
        var gym = Monthly("Pay the gym", 28);
        var invoice = Monthly("Send the invoice", 1);

        var rows = Rows(
            [Cost(rent, "Rent", 2600m), Cost(gym, "Gym", 120m), Cost(invoice, "Salary", 8400m, CategoryKind.Income)],
            [rent, gym, invoice]);

        Assert.Equal(["Gym", "Rent"], rows.Expenses.Select(row => row.Cost.Name));
        Assert.Equal(["Salary"], rows.Income.Select(row => row.Cost.Name));
        Assert.Equal(3, rows.Count);
        Assert.Equal(2720m, rows.MonthlyExpenses);
        Assert.Equal(8400m, rows.MonthlyIncome);
        Assert.Equal(5680m, rows.Net);
    }

    [Fact]
    public void Costs_of_other_budgets_and_deleted_costs_are_left_out()
    {
        var rent = Monthly("Pay the rent", 10);
        var gym = Monthly("Pay the gym", 28);
        var deleted = Cost(gym, "Gym", 120m);
        deleted.ApplyAll([new FixedCostDeleted(deleted.Id, User, DateTimeOffset.UnixEpoch)]);

        var rows = Rows([Cost(rent, "Rent", 2600m, budgetId: Guid.NewGuid()), deleted], [rent, gym]);

        Assert.Equal(0, rows.Count);
    }

    [Fact]
    public void An_entry_of_this_month_marks_the_cost_recorded_on_its_latest_day()
    {
        var rent = Monthly("Pay the rent", 10);
        var cost = Cost(rent, "Rent", 2600m);

        var rows = Rows([cost], [rent], [Accrued(cost, new DateOnly(2026, 11, 10)), Accrued(cost, new DateOnly(2026, 12, 2)),
            Accrued(cost, new DateOnly(2026, 12, 10))]);

        var row = Assert.Single(rows.Expenses);
        Assert.Equal(new DateOnly(2026, 12, 10), row.Recorded);
        Assert.Equal(1, rows.RecordedCount);
    }

    [Fact]
    public void An_unrecorded_repeating_cost_is_due_on_the_next_open_day()
    {
        var rent = Monthly("Pay the rent", 20);

        var row = Assert.Single(Rows([Cost(rent, "Rent", 2600m)], [rent]).Expenses);

        Assert.Null(row.Recorded);
        Assert.Equal(new DateOnly(2026, 12, 20), row.Due);
        Assert.Equal("Home › Bills", row.Path);
    }

    [Fact]
    public void A_one_time_task_is_due_on_its_date_until_completed()
    {
        var insurance = Due("Pay the car insurance", new DateOnly(2027, 1, 20));
        var done = Due("Pay the fine", new DateOnly(2026, 12, 1));
        done.ApplyAll(TodoTask.Decide(done, new CompleteTask(Guid.NewGuid(), User, done.Id, Today), DateTimeOffset.UnixEpoch));

        var rows = Rows([Cost(insurance, "Insurance", 900m), Cost(done, "Fine", 100m)], [insurance, done]);

        Assert.Equal(new DateOnly(2027, 1, 20), rows.Expenses.Single(row => row.Cost.Name == "Insurance").Due);
        Assert.Null(rows.Expenses.Single(row => row.Cost.Name == "Fine").Due);
    }

    [Fact]
    public void A_deleted_or_unseen_task_is_missing()
    {
        var deleted = Monthly("Pay streaming", 5);
        deleted.ApplyAll(TodoTask.Decide(deleted, new DeleteTask(Guid.NewGuid(), User, deleted.Id), DateTimeOffset.UnixEpoch));
        var elsewhere = NewTask("Pay the nanny", Guid.NewGuid());
        var unseen = Monthly("Not in the replica", 5);

        var rows = Rows([Cost(deleted, "Streaming", 49m), Cost(elsewhere, "Nanny", 900m), Cost(unseen, "Other", 10m)],
            [deleted, elsewhere]);

        Assert.All(rows.Expenses, row => Assert.True(row.TaskMissing));
        Assert.All(rows.Expenses, row => Assert.Null(row.Due));
    }

    [Fact]
    public void Dues_hold_every_cost_with_a_due_day_for_the_month_end_forecast()
    {
        var rent = Monthly("Pay rent", 20);
        var salary = Monthly("Salary day", 28);
        var recorded = Monthly("Pay internet", 2);
        var internet = Cost(recorded, "Internet", 65m);

        var rows = Rows([Cost(rent, "Rent", 2600m), Cost(salary, "Salary", 8400m, CategoryKind.Income), internet],
            [rent, salary, recorded], [Accrued(internet, new DateOnly(2026, 12, 2))]);

        Assert.Equal([("Rent", new DateOnly(2026, 12, 20)), ("Salary", new DateOnly(2026, 12, 28))],
            rows.Dues.Select(due => (due.Cost.Name, due.Due)).OrderBy(due => due.Name));
    }
}
