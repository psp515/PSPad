using PSPad.Abstractions;
using PSPad.Module.Money.Budgets;
using PSPad.Module.Money.Entries;
using PSPad.TestInfrastructure;
using static PSPad.Module.Money.Tests.Given;

namespace PSPad.Module.Money.Tests.Entries;

[UnitTest]
public class MoveEntryTests
{
    static MoveEntry Move(MoneyEntry entry, Budget to, Guid? actor = null, Guid? newId = null) =>
        new(Guid.NewGuid(), actor ?? Owner, entry.Id, to.Id, newId ?? Guid.NewGuid());

    static IReadOnlyList<(Aggregate Aggregate, IReadOnlyList<DomainEvent> Events)> Write(
        MoneyEntry entry, Budget from, Budget to, MoveEntry move, MoneyEntry? existing = null) =>
        MoneyEntryMove.Write(entry, from, to, [entry], existing, move, Now);

    static string Rejection(MoneyEntry entry, Budget from, Budget to, MoveEntry move, IReadOnlyList<MoneyEntry>? entries = null) =>
        Assert.Throws<DomainRejectedException>(
            () => MoneyEntryMove.Write(entry, from, to, entries ?? [entry], null, move, Now)).Message;

    static MoneyEntry Moved(IReadOnlyList<(Aggregate Aggregate, IReadOnlyList<DomainEvent> Events)> written, Guid id) =>
        written.Select(item => item.Aggregate).OfType<MoneyEntry>().Single(entry => entry.Id == id);

    static Budget ABudgetOf(Guid owner, string name)
    {
        var budget = new Budget();
        budget.ApplyAll(Budget.Decide(null, new CreateBudget(Guid.NewGuid(), owner, Guid.NewGuid(), name), Now));
        return budget;
    }

    [Fact]
    public void MovingAnExpenseDeletesItAndRecordsACopyInTheOtherBudget()
    {
        var from = ABudget();
        var to = ABudgetOf(Owner, "Holiday");
        var entry = AnExpense(from, "Food", money: new Money(12.5m, "EUR", 4.25m, new DateOnly(2026, 10, 8)), name: "Sunscreen");
        var move = Move(entry, to);

        var written = Write(entry, from, to, move);

        var original = Moved(written, entry.Id);
        var copy = Moved(written, move.NewEntryId);
        Assert.True(original.Deleted);
        Assert.False(copy.Deleted);
        Assert.Equal(to.Id, copy.BudgetId);
        Assert.Equal(to.UserId, copy.UserId);
        Assert.Equal(CategoryKind.Expense, copy.Kind);
        Assert.Equal("Sunscreen", copy.Name);
        Assert.Equal("Food", copy.Category);
        Assert.Equal(entry.Money, copy.Money);
        Assert.Equal(entry.Date, copy.Date);
        Assert.Equal(entry.Note, copy.Note);
        Assert.IsType<MoneyEntryMoved>(Assert.Single(written.Single(item => item.Aggregate == original).Events));
    }

    [Fact]
    public void AnIncomeMovesAsAnIncome()
    {
        var from = ABudget();
        var to = ABudgetOf(Owner, "Holiday");
        var entry = AnIncome(from, "Salary");
        var move = Move(entry, to);

        Assert.Equal(CategoryKind.Income, Moved(Write(entry, from, to, move), move.NewEntryId).Kind);
    }

    [Fact]
    public void ACategoryTheOtherBudgetLacksIsAddedThere()
    {
        var from = ABudget();
        var to = ABudgetOf(Owner, "Holiday");
        var entry = AnExpense(from, "Diving");

        var written = Write(entry, from, to, Move(entry, to));

        Assert.Contains("Diving", to.ExpenseCategories);
        Assert.Contains(written, item => item.Aggregate == to && item.Events.Count > 0);
    }

    [Fact]
    public void TheCategoryTakesTheOtherBudgetsSpelling()
    {
        var from = ABudget();
        var to = ABudgetOf(Owner, "Holiday");
        var entry = AnExpense(from, "Eating Out");
        var move = Move(entry, to);

        var written = Write(entry, from, to, move);

        Assert.Equal("Eating Out", Moved(written, move.NewEntryId).Category);
        Assert.DoesNotContain(written, item => item.Aggregate == to && item.Events.Count > 0);
    }

    [Fact]
    public void AMemberCanMoveIntoAnotherOwnersBudgetAndTheCopyBelongsToThatOwner()
    {
        var from = ABudget();
        var to = Join(Share(ABudgetOf(Member, "Shared")), Owner);
        var entry = AnExpense(from, "Food");
        var move = Move(entry, to);

        Assert.Equal(Member, Moved(Write(entry, from, to, move), move.NewEntryId).UserId);
    }

    [Fact]
    public void MovingToItsOwnBudgetChangesNothing()
    {
        var from = ABudget();
        var entry = AnExpense(from, "Food");

        var written = Write(entry, from, from, Move(entry, from));

        Assert.All(written, item => Assert.Empty(item.Events));
        Assert.False(entry.Deleted);
    }

    [Fact]
    public void AReturnCannotMove()
    {
        var from = ABudget();
        var to = ABudgetOf(Owner, "Holiday");
        var purchase = AnExpense(from, "Food", amount: 50m);
        var returned = AReturn(purchase, from, 10m);

        Assert.Equal("A return can't move to another budget.", Rejection(returned, from, to, Move(returned, to), [purchase, returned]));
    }

    [Fact]
    public void APurchaseWithReturnsCannotMove()
    {
        var from = ABudget();
        var to = ABudgetOf(Owner, "Holiday");
        var purchase = AnExpense(from, "Food", amount: 50m);
        var returned = AReturn(purchase, from, 10m);

        Assert.Equal("A purchase with returns can't move to another budget.",
            Rejection(purchase, from, to, Move(purchase, to), [purchase, returned]));
    }

    [Fact]
    public void AnEntryFromAFixedCostCannotMove()
    {
        var from = ABudget();
        var to = ABudgetOf(Owner, "Holiday");
        var entry = new MoneyEntry();
        entry.ApplyAll([new ExpenseRecorded(Guid.NewGuid(), Owner, Now, from.Id, "Rent", "Home", new Money(1000m, "PLN", 1m, Today), Today, null)
            { FixedCostId = Guid.NewGuid() }]);

        Assert.Equal("An entry from a fixed cost can't move to another budget.", Rejection(entry, from, to, Move(entry, to)));
    }

    [Fact]
    public void BothBudgetsMustBeWritable()
    {
        var from = ABudget();
        var entry = AnExpense(from, "Food");
        var archivedTo = Archive(ABudgetOf(Owner, "Old"));
        Assert.Equal("This budget is archived.", Rejection(entry, from, archivedTo, Move(entry, archivedTo)));

        var archivedFrom = ABudget();
        var stuck = AnExpense(archivedFrom, "Food");
        Archive(archivedFrom);
        var holiday = ABudgetOf(Owner, "Holiday");
        Assert.Equal("This budget is archived.", Rejection(stuck, archivedFrom, holiday, Move(stuck, holiday)));
    }

    [Fact]
    public void ABudgetThePersonDoesNotBelongToIsMissing()
    {
        var from = ABudget();
        var entry = AnExpense(from, "Food");
        var foreign = ABudgetOf(Stranger, "Theirs");

        var rejection = Assert.Throws<DomainRejectedException>(
            () => MoneyEntryMove.Write(entry, from, foreign, [entry], null, Move(entry, foreign), Now));

        Assert.Equal("That budget does not exist.", rejection.Message);
        Assert.True(rejection.Unrecoverable);
    }

    [Fact]
    public void ADeletedEntryIsMissing()
    {
        var from = ABudget();
        var entry = Delete(AnExpense(from, "Food"), from);
        var to = ABudgetOf(Owner, "Holiday");

        Assert.Equal("That entry does not exist.", Rejection(entry, from, to, Move(entry, to)));
    }

    [Fact]
    public void TheNewIdMustBeFree()
    {
        var from = ABudget();
        var to = ABudgetOf(Owner, "Holiday");
        var entry = AnExpense(from, "Food");
        var taken = AnExpense(to, "Food");

        var rejection = Assert.Throws<DomainRejectedException>(
            () => MoneyEntryMove.Write(entry, from, to, [entry], taken, Move(entry, to, newId: taken.Id), Now));

        Assert.Equal("That entry already exists.", rejection.Message);
    }
}
