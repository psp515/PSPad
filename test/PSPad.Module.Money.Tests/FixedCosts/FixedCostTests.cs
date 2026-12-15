using PSPad.Abstractions;
using PSPad.Module.Money.Budgets;
using PSPad.Module.Money.FixedCosts;
using PSPad.TestInfrastructure;
using static PSPad.Module.Money.Tests.Given;

namespace PSPad.Module.Money.Tests.FixedCosts;

[UnitTest]
public class FixedCostTests
{
    static CreateFixedCost Create(Budget budget, Guid taskId, string name = "Rent", string category = "Home",
        decimal amount = 100m, Guid? by = null) =>
        new(Guid.NewGuid(), by ?? Owner, budget.Id, taskId, CategoryKind.Expense, name, category, amount);

    static EditFixedCost Edit(FixedCost cost, string? name = null, string? category = null, decimal? amount = null) =>
        new(Guid.NewGuid(), Owner, cost.Id, cost.Kind, name ?? cost.Name, category ?? cost.Category, amount ?? cost.Amount);

    static string Rejection(FixedCost? cost, Budget? budget, ICommand command) =>
        Assert.Throws<DomainRejectedException>(() => FixedCost.Decide(cost, budget, command, Now)).Message;

    [Fact]
    public void CreatingFoldsEveryFieldUnderTheTaskDerivedId()
    {
        var budget = ABudget();
        var taskId = Guid.NewGuid();
        var cost = new FixedCost();

        cost.ApplyAll(FixedCost.Decide(null, budget, Create(budget, taskId, "  Rent ", "home", 1200.5m), Now));

        Assert.Equal(FixedCost.IdFor(taskId), cost.Id);
        Assert.Equal(budget.UserId, cost.UserId);
        Assert.Equal(budget.Id, cost.BudgetId);
        Assert.Equal(taskId, cost.TaskId);
        Assert.Equal(CategoryKind.Expense, cost.Kind);
        Assert.Equal("Rent", cost.Name);
        Assert.Equal("Home", cost.Category);
        Assert.Equal(1200.5m, cost.Amount);
        Assert.Equal(Now, cost.LinkedAt);
        Assert.False(cost.Deleted);
    }

    [Fact]
    public void IdForIsStableAndDiffersPerTask()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        Assert.Equal(FixedCost.IdFor(first), FixedCost.IdFor(first));
        Assert.NotEqual(FixedCost.IdFor(first), FixedCost.IdFor(second));
        Assert.NotEqual(first, FixedCost.IdFor(first));
    }

    [Fact]
    public void ASecondFixedCostForTheSameTaskIsRejected()
    {
        var budget = ABudget();
        var existing = AFixedCost(budget);

        Assert.Equal("That task already pays a fixed cost.", Rejection(existing, budget, Create(budget, existing.TaskId)));
    }

    [Fact]
    public void ASecondFixedCostForTheSameTaskIsUnrecoverable()
    {
        var budget = ABudget();
        var existing = AFixedCost(budget);

        var rejection = Assert.Throws<DomainRejectedException>(() =>
            FixedCost.Decide(existing, budget, Create(budget, existing.TaskId), Now));

        Assert.True(rejection.Unrecoverable);
    }

    [Fact]
    public void CreatingOverADeletedOneRevivesIt()
    {
        var budget = ABudget();
        var existing = AFixedCost(budget, amount: 50m);
        existing.ApplyAll(FixedCost.Decide(existing, budget, new DeleteFixedCost(Guid.NewGuid(), Owner, existing.Id), Now));
        var later = Now.AddDays(3);

        existing.ApplyAll(FixedCost.Decide(existing, budget, Create(budget, existing.TaskId, "Gym", "Health", 80m), later));

        Assert.False(existing.Deleted);
        Assert.Equal("Gym", existing.Name);
        Assert.Equal("Health", existing.Category);
        Assert.Equal(80m, existing.Amount);
        Assert.Equal(later, existing.LinkedAt);
    }

    [Fact]
    public void AMemberOfASharedBudgetCanCreate()
    {
        var budget = Join(Share(ABudget()));
        var cost = new FixedCost();

        cost.ApplyAll(FixedCost.Decide(null, budget, Create(budget, Guid.NewGuid(), by: Member), Now));

        Assert.Equal(budget.UserId, cost.UserId);
    }

    [Fact]
    public void AStrangerIsRejected()
    {
        var budget = ABudget();

        Assert.Equal("That budget does not exist.",
            Rejection(null, budget, Create(budget, Guid.NewGuid(), by: Stranger)));
    }

    [Fact]
    public void AnArchivedBudgetRejects()
    {
        var budget = Archive(ABudget());

        Assert.Equal("This budget is archived.", Rejection(null, budget, Create(budget, Guid.NewGuid())));
    }

    [Fact]
    public void AnAmountOfZeroIsRejected()
    {
        var budget = ABudget();

        Assert.Equal("A fixed cost needs an amount above zero.",
            Rejection(null, budget, Create(budget, Guid.NewGuid(), amount: 0m)));
    }

    [Fact]
    public void AnAmountWithThreeDecimalsIsRejected()
    {
        var budget = ABudget();

        Assert.Equal("An amount has at most 2 decimal places.",
            Rejection(null, budget, Create(budget, Guid.NewGuid(), amount: 1.234m)));
    }

    [Fact]
    public void ANameIsRequired()
    {
        var budget = ABudget();

        Assert.Equal("A fixed cost needs a name.", Rejection(null, budget, Create(budget, Guid.NewGuid(), name: "  ")));
    }

    [Fact]
    public void ANameLongerThanTheLimitIsRejected()
    {
        var budget = ABudget();

        Assert.Equal($"A fixed cost name is at most {ContentLimits.Name} characters.",
            Rejection(null, budget, Create(budget, Guid.NewGuid(), name: new string('a', ContentLimits.Name + 1))));
    }

    [Fact]
    public void AnUnknownCategoryIsAddedToTheBudget()
    {
        var budget = ABudget();

        var writes = FixedCostCascade.Write(null, budget, Create(budget, Guid.NewGuid(), category: "Pets"), Now);

        Assert.Equal(2, writes.Count);
        Assert.Contains("Pets", budget.ExpenseCategories);
    }

    [Fact]
    public void EditingChangesTheFields()
    {
        var budget = ABudget();
        var cost = AFixedCost(budget);

        cost.ApplyAll(FixedCost.Decide(cost, budget, Edit(cost, "Flat", "Food", 90m), Now));

        Assert.Equal(("Flat", "Food", 90m), (cost.Name, cost.Category, cost.Amount));
    }

    [Fact]
    public void AnEditThatChangesNothingEmitsNothing()
    {
        var budget = ABudget();
        var cost = AFixedCost(budget);

        Assert.Empty(FixedCost.Decide(cost, budget, Edit(cost), Now));
    }

    [Fact]
    public void EditingAMissingFixedCostIsUnrecoverable()
    {
        var cost = AFixedCost(ABudget());

        var rejection = Assert.Throws<DomainRejectedException>(() => FixedCost.Decide(null, null, Edit(cost), Now));

        Assert.Equal("That fixed cost no longer exists.", rejection.Message);
        Assert.True(rejection.Unrecoverable);
    }

    [Fact]
    public void RelinkMovesTheFixedCostToTheNewTaskId()
    {
        var budget = ABudget();
        var cost = AFixedCost(budget, name: "Rent", category: "Home", amount: 70m);
        var newTask = Guid.NewGuid();

        var moved = FixedCostCascade.Relink(cost, null, budget,
            new RelinkFixedCost(Guid.NewGuid(), Owner, cost.Id, newTask), Now);

        var created = (FixedCost)moved[1].Aggregate;
        Assert.True(cost.Deleted);
        Assert.Equal(FixedCost.IdFor(newTask), created.Id);
        Assert.Equal(newTask, created.TaskId);
        Assert.False(created.Deleted);
        Assert.Equal(("Rent", "Home", 70m, budget.Id), (created.Name, created.Category, created.Amount, created.BudgetId));
    }

    [Fact]
    public void RelinkingToALinkedTaskIsRejected()
    {
        var budget = ABudget();
        var cost = AFixedCost(budget);
        var other = AFixedCost(budget);

        var rejection = Assert.Throws<DomainRejectedException>(() => FixedCostCascade.Relink(cost, other, budget,
            new RelinkFixedCost(Guid.NewGuid(), Owner, cost.Id, other.TaskId), Now));

        Assert.Equal("That task already pays a fixed cost.", rejection.Message);
        Assert.True(rejection.Unrecoverable);
    }

    [Fact]
    public void RelinkingToTheSameTaskIsANoOp()
    {
        var budget = ABudget();
        var cost = AFixedCost(budget);

        Assert.Empty(FixedCostCascade.Relink(cost, cost, budget,
            new RelinkFixedCost(Guid.NewGuid(), Owner, cost.Id, cost.TaskId), Now));
        Assert.False(cost.Deleted);
    }

    [Fact]
    public void DeletingTwiceIsANoOp()
    {
        var budget = ABudget();
        var cost = AFixedCost(budget);
        var delete = new DeleteFixedCost(Guid.NewGuid(), Owner, cost.Id);

        cost.ApplyAll(FixedCost.Decide(cost, budget, delete, Now));

        Assert.True(cost.Deleted);
        Assert.Empty(FixedCost.Decide(cost, budget, delete, Now));
    }
}
