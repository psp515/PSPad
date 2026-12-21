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
public class FixedCostsDueTests
{
    static readonly DateOnly Today = new(2026, 12, 21);
    static readonly Budget Household = MoneyEntries.ABudget("Household");
    static readonly Guid User = Household.UserId;
    static readonly Area Home = NewArea();
    static readonly TaskList Bills = NewList();

    [Fact]
    public void Unrecorded_costs_come_nearest_due_first_three_at_most_with_the_count_of_all()
    {
        var gym = Monthly("Pay the gym", 28);
        var power = Monthly("Pay electricity", 22);
        var net = Monthly("Pay internet", 24);
        var salary = Monthly("Send the invoice", 23);
        var rent = Monthly("Pay the rent", 10);
        var rentCost = Cost(rent, "Rent", 2600m);

        var due = FixedCostsDue.Of(Rows(
            [Cost(gym, "Gym", 129m), Cost(power, "Electricity", 210m), Cost(net, "Internet", 65m),
                Cost(salary, "Salary", 8400m, CategoryKind.Income), rentCost],
            [gym, power, net, salary, rent],
            [Accrued(rentCost, new DateOnly(2026, 12, 10))]));

        Assert.Equal(["Electricity", "Salary", "Internet"], due.Rows.Select(row => row.Cost.Name));
        Assert.Equal(4, due.Unrecorded);
        Assert.Equal(5, due.Total);
        Assert.False(due.AllRecorded);
    }

    [Fact]
    public void Costs_without_a_due_day_come_after_those_with_one()
    {
        var unseen = Monthly("Not in the replica", 5);
        var power = Monthly("Pay electricity", 22);

        var due = FixedCostsDue.Of(Rows([Cost(unseen, "Alarm", 30m), Cost(power, "Electricity", 210m)], [power]));

        Assert.Equal(["Electricity", "Alarm"], due.Rows.Select(row => row.Cost.Name));
    }

    [Fact]
    public void All_recorded_leaves_no_rows()
    {
        var rent = Monthly("Pay the rent", 10);
        var cost = Cost(rent, "Rent", 2600m);

        var due = FixedCostsDue.Of(Rows([cost], [rent], [Accrued(cost, new DateOnly(2026, 12, 10))]));

        Assert.Empty(due.Rows);
        Assert.True(due.AllRecorded);
        Assert.False(due.Hidden);
    }

    [Fact]
    public void No_fixed_costs_hides_the_tile() =>
        Assert.True(FixedCostsDue.Of(FixedCostRows.None).Hidden);

    [Fact]
    public void A_one_time_task_not_done_ticks()
    {
        var insurance = Due("Pay the car insurance", new DateOnly(2026, 12, 30));

        Assert.True(FixedCostsDue.Ticks(Single(insurance), Today));
    }

    [Fact]
    public void A_repeating_task_ticks_only_when_today_is_an_open_occurrence()
    {
        var today = Monthly("Pay electricity", Today.Day);
        var later = Monthly("Pay the gym", 28);
        var ticked = Monthly("Pay internet", Today.Day);
        ticked.ApplyAll(TodoTask.Decide(ticked, new CompleteOccurrence(Guid.NewGuid(), User, ticked.Id, Today, true),
            DateTimeOffset.UnixEpoch));

        Assert.True(FixedCostsDue.Ticks(Single(today), Today));
        Assert.False(FixedCostsDue.Ticks(Single(later), Today));
        Assert.False(FixedCostsDue.Ticks(Single(ticked), Today));
    }

    [Fact]
    public void A_missing_task_or_a_done_one_time_task_does_not_tick()
    {
        var unseen = Monthly("Not in the replica", 5);
        var fine = Due("Pay the fine", new DateOnly(2026, 11, 30));
        fine.ApplyAll(TodoTask.Decide(fine, new CompleteTask(Guid.NewGuid(), User, fine.Id, Today), DateTimeOffset.UnixEpoch));

        var missing = Assert.Single(Rows([Cost(unseen, "Alarm", 30m)], []).Expenses);

        Assert.False(FixedCostsDue.Ticks(missing, Today));
        Assert.False(FixedCostsDue.Ticks(Single(fine), Today));
    }

    static FixedCostRow Single(TodoTask task) => Assert.Single(Rows([Cost(task, task.Name, 10m)], [task]).Expenses);

    static FixedCostRows Rows(IReadOnlyList<FixedCost> costs, IReadOnlyList<TodoTask> tasks,
        IReadOnlyList<MoneyEntry>? entries = null) =>
        FixedCostRows.For(Household.Id, costs, entries ?? [], tasks, [Bills], [Home], Today);

    static Area NewArea()
    {
        var area = new Area();
        area.ApplyAll(Area.Decide(null, new CreateArea(Guid.NewGuid(), User, Guid.NewGuid(), "Home", 0), DateTimeOffset.UnixEpoch));
        return area;
    }

    static TaskList NewList()
    {
        var list = new TaskList();
        list.ApplyAll(TaskList.Decide(null, new CreateTaskList(Guid.NewGuid(), User, Guid.NewGuid(), Home.Id, "Bills"),
            DateTimeOffset.UnixEpoch));
        return list;
    }

    static TodoTask NewTask(string name)
    {
        var task = new TodoTask();
        task.ApplyAll(TodoTask.Decide(null, new CreateTask(Guid.NewGuid(), User, Guid.NewGuid(), Bills.Id, name),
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

    static FixedCost Cost(TodoTask task, string name, decimal amount, CategoryKind kind = CategoryKind.Expense)
    {
        var cost = new FixedCost();
        cost.ApplyAll([new FixedCostCreated(FixedCost.IdFor(task.Id), User, DateTimeOffset.UnixEpoch,
            Household.Id, task.Id, kind, name, "Home", amount)]);
        return cost;
    }

    static MoneyEntry Accrued(FixedCost cost, DateOnly day)
    {
        var entry = new MoneyEntry();
        entry.ApplyAll([new ExpenseRecorded(Guid.NewGuid(), User, DateTimeOffset.UnixEpoch, Household.Id, cost.Name,
            cost.Category, new Money(cost.Amount, "PLN", 1m, day), day, null) { FixedCostId = cost.Id }]);
        return entry;
    }
}
