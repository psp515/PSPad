using PSPad.Abstractions;
using PSPad.Module.Money.Budgets;
using PSPad.Module.Money.Entries;
using PSPad.Module.Money.FixedCosts;
using PSPad.TestInfrastructure;
using static PSPad.Module.Money.Tests.Given;

namespace PSPad.Module.Money.Tests.FixedCosts;

[UnitTest]
public class AccrueFixedCostTests
{
    static readonly DateOnly TenthOfNovember = new(2026, 11, 10);
    static readonly DateOnly TenthOfDecember = new(2026, 12, 10);

    static AccrueFixedCost Accrue(FixedCost cost, DateOnly? occurrence = null, DateOnly? day = null) =>
        new(Guid.NewGuid(), Owner, cost.Id, occurrence, day ?? TenthOfNovember);

    static MoneyEntry Accrued(IReadOnlyList<(Aggregate Aggregate, IReadOnlyList<DomainEvent> Events)> staged)
    {
        var entry = new MoneyEntry();
        entry.ApplyAll(staged.Single(item => item.Aggregate is MoneyEntry).Events);
        return entry;
    }

    [Fact]
    public void AccruingAnExpenseRecordsTheFixedAmountOnTheDay()
    {
        var budget = ABudget();
        var cost = AFixedCost(budget, name: "Rent", category: "Home", amount: 1200m);
        var entry = Accrued(FixedCost.Accrue(cost, budget, null, Accrue(cost, TenthOfNovember), Now));

        Assert.Equal(CategoryKind.Expense, entry.Kind);
        Assert.Equal("Rent", entry.Name);
        Assert.Equal("Home", entry.Category);
        Assert.Equal(new Money(1200m, "PLN", 1m, TenthOfNovember), entry.Money);
        Assert.Equal(TenthOfNovember, entry.Date);
        Assert.Equal(cost.Id, entry.FixedCostId);
        Assert.Equal(budget.UserId, entry.UserId);
        Assert.Equal(budget.Id, entry.BudgetId);
        Assert.Equal(FixedCost.EntryIdFor(cost.Id, TenthOfNovember), entry.Id);
    }

    [Fact]
    public void AccruingAnIncomeUsesTheIncomeKind()
    {
        var budget = ABudget();
        var cost = AFixedCost(budget, name: "Pension", category: "Salary", kind: CategoryKind.Income);
        var entry = Accrued(FixedCost.Accrue(cost, budget, null, Accrue(cost), Now));

        Assert.Equal(CategoryKind.Income, entry.Kind);
        Assert.Equal(cost.Id, entry.FixedCostId);
    }

    [Fact]
    public void TheSameOccurrenceAccruesOnce()
    {
        var budget = ABudget();
        var cost = AFixedCost(budget);
        var existing = Accrued(FixedCost.Accrue(cost, budget, null, Accrue(cost, TenthOfNovember), Now));

        Assert.Empty(FixedCost.Accrue(cost, budget, existing, Accrue(cost, TenthOfNovember), Now));
    }

    [Fact]
    public void AnEntryDeletedByHandStaysDeleted()
    {
        var budget = ABudget();
        var cost = AFixedCost(budget);
        var existing = Delete(Accrued(FixedCost.Accrue(cost, budget, null, Accrue(cost, TenthOfNovember), Now)), budget);

        Assert.Empty(FixedCost.Accrue(cost, budget, existing, Accrue(cost, TenthOfNovember), Now));
    }

    [Fact]
    public void EachOccurrenceGetsItsOwnEntry()
    {
        var id = Guid.NewGuid();

        Assert.NotEqual(FixedCost.EntryIdFor(id, TenthOfNovember), FixedCost.EntryIdFor(id, TenthOfDecember));
        Assert.Equal(FixedCost.EntryIdFor(id, TenthOfNovember), FixedCost.EntryIdFor(id, TenthOfNovember));
        Assert.NotEqual(FixedCost.EntryIdFor(id, null), FixedCost.EntryIdFor(id, TenthOfNovember));
        Assert.NotEqual(id, FixedCost.EntryIdFor(id, null));
    }

    [Fact]
    public void AMissingCategoryIsAddedBack()
    {
        var budget = ABudget();
        var cost = AFixedCost(budget, category: "Rent");
        var staged = FixedCost.Accrue(cost, budget, null, Accrue(cost), Now);

        budget.ApplyAll(staged.Single(item => item.Aggregate is Budget).Events);
        Assert.Contains("Rent", budget.ExpenseCategories);
    }

    [Fact]
    public void AccruingNeedsNoMembershipOfTheCommandUser()
    {
        var budget = ABudget();
        var cost = AFixedCost(budget, category: "Rent");
        var stranger = new AccrueFixedCost(Guid.NewGuid(), Stranger, cost.Id, null, TenthOfNovember);
        var staged = FixedCost.Accrue(cost, budget, null, stranger, Now);

        Assert.Equal(cost.Id, Accrued(staged).FixedCostId);
        budget.ApplyAll(staged.Single(item => item.Aggregate is Budget).Events);
        Assert.Contains("Rent", budget.ExpenseCategories);
    }

    [Fact]
    public void ADeletedFixedCostRejects()
    {
        var budget = ABudget();
        var cost = AFixedCost(budget);
        cost.ApplyAll(FixedCost.Decide(cost, budget, new DeleteFixedCost(Guid.NewGuid(), Owner, cost.Id), Now));

        Assert.Equal("That fixed cost no longer exists.",
            Assert.Throws<DomainRejectedException>(() => FixedCost.Accrue(cost, budget, null, Accrue(cost), Now)).Message);
    }

    [Fact]
    public void AMissingFixedCostRejects()
    {
        var cost = AFixedCost(ABudget());

        Assert.Equal("That fixed cost no longer exists.",
            Assert.Throws<DomainRejectedException>(() => FixedCost.Accrue(null, null, null, Accrue(cost), Now)).Message);
    }

    [Fact]
    public void AMissingBudgetRejects()
    {
        var cost = AFixedCost(ABudget());

        Assert.Equal("That budget does not exist.",
            Assert.Throws<DomainRejectedException>(() => FixedCost.Accrue(cost, null, null, Accrue(cost), Now)).Message);
    }

    [Fact]
    public void AnArchivedBudgetRejects()
    {
        var budget = ABudget();
        var cost = AFixedCost(budget);
        Archive(budget);

        Assert.Equal("This budget is archived.",
            Assert.Throws<DomainRejectedException>(() => FixedCost.Accrue(cost, budget, null, Accrue(cost), Now)).Message);
    }

    [Fact]
    public void EditingAnAccruedEntryKeepsItsFixedCost()
    {
        var budget = ABudget();
        var cost = AFixedCost(budget);
        var entry = Accrued(FixedCost.Accrue(cost, budget, null, Accrue(cost), Now));

        entry.ApplyAll(MoneyEntry.Decide(entry, budget,
            new EditEntry(Guid.NewGuid(), Owner, entry.Id, "Rent, raised", entry.Category,
                new Money(1300m, "PLN", 1m, entry.Date), entry.Date, null), Now));

        Assert.Equal("Rent, raised", entry.Name);
        Assert.Equal(cost.Id, entry.FixedCostId);
    }
}
