using PSPad.App.State;
using PSPad.Module.Money.Budgets;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State;

[UnitTest]
public class HomeBudgetTests
{
    static readonly Guid Me = Guid.NewGuid();
    static readonly DateTimeOffset Start = new(2026, 10, 1, 8, 0, 0, TimeSpan.Zero);

    static Budget Owned(string name, int day)
    {
        var budget = new Budget();
        budget.ApplyAll(Budget.Decide(null, new CreateBudget(Guid.NewGuid(), Me, Guid.NewGuid(), name), Start.AddDays(day)));
        return budget;
    }

    static Budget Archived(Budget budget)
    {
        budget.ApplyAll(Budget.Decide(budget, new ArchiveBudget(Guid.NewGuid(), Me, budget.Id), Start.AddDays(30)));
        return budget;
    }

    [Fact]
    public void NoBudgetsGiveNone() => Assert.Null(HomeBudget.Pick([], Me, null));

    [Fact]
    public void WithoutAChoiceTheFirstBudgetIsHome()
    {
        var first = Owned("Household", 1);
        var second = Owned("Trip", 2);

        Assert.Same(first, HomeBudget.Pick([second, first], Me, null));
    }

    [Fact]
    public void TheChosenBudgetIsHome()
    {
        var first = Owned("Household", 1);
        var second = Owned("Trip", 2);

        Assert.Same(second, HomeBudget.Pick([first, second], Me, second.Id));
    }

    [Fact]
    public void AnArchivedChoiceFallsBackToTheFirstOpenBudget()
    {
        var first = Archived(Owned("Old", 1));
        var second = Owned("Household", 2);

        Assert.Same(second, HomeBudget.Pick([first, second], Me, first.Id));
    }

    [Fact]
    public void AnUnknownChoiceFallsBack()
    {
        var only = Owned("Household", 1);

        Assert.Same(only, HomeBudget.Pick([only], Me, Guid.NewGuid()));
    }

    [Fact]
    public void ChoicesLeaveOutArchivedBudgets()
    {
        var open = Owned("Household", 1);
        var archived = Archived(Owned("Old", 2));

        Assert.Equal([open], HomeBudget.Choices([archived, open], Me));
    }
}
