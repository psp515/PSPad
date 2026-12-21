using PSPad.Abstractions;
using PSPad.Module.Money.Budgets;
using PSPad.Module.Money.Entries;
using PSPad.Module.Money.FixedCosts;
using PSPad.Module.Money.Reading;
using PSPad.Module.Money.Values;
using PSPad.TestInfrastructure;
using static PSPad.Module.Money.Tests.Given;

namespace PSPad.Module.Money.Tests.Reading;

[UnitTest]
public class MonthEndForecastTests
{
    static DateOnly On(int month, int day) => new(2026, month, day);

    static MoneyEntry AccruedOn(FixedCost cost, Budget budget, DateOnly day)
    {
        var entry = new MoneyEntry();
        entry.ApplyAll(FixedCost.Accrue(cost, budget, null, new AccrueFixedCost(Guid.NewGuid(), Owner, cost.Id, day, day), Now)
            .Single(item => item.Aggregate is MoneyEntry).Events);
        return entry;
    }

    [Fact]
    public void SoFarPlusTheUsualPaceForTheRemainingDays()
    {
        var budget = ABudget();
        var entries = new[]
        {
            AnExpense(budget, "Food", 620m, On(9, 3)),
            AnIncome(budget, "Salary", 1000m, On(10, 2)),
            AnExpense(budget, "Food", 300m, On(10, 3))
        };

        var forecast = MonthEndForecast.For(entries, [], October, On(10, 10))!;

        Assert.Equal((1000m, 300m), (forecast.IncomeSoFar, forecast.ExpensesSoFar));
        Assert.Equal(21, forecast.RemainingDays);
        Assert.Equal(420m, forecast.UsualExpensesDue);
        Assert.Equal(1000m - 300m - 420m, forecast.Net);
        Assert.Equal(1, forecast.SampledMonths);
    }

    [Fact]
    public void AFixedCostDueLaterThisMonthAndNotYetRecordedCountsOnce()
    {
        var budget = ABudget();
        var rent = AFixedCost(budget, name: "Rent", amount: 2000m);
        var salary = AFixedCost(budget, name: "Salary", category: "Salary", amount: 5000m, kind: CategoryKind.Income);
        var entries = new[] { AnExpense(budget, "Food", 310m, On(9, 3)) };

        var forecast = MonthEndForecast.For(entries,
            [new FixedCostDue(rent, On(10, 20)), new FixedCostDue(salary, On(10, 28))], October, On(10, 10))!;

        Assert.Equal((2000m, 5000m, 2), (forecast.FixedExpensesDue, forecast.FixedIncomeDue, forecast.FixedDueCount));
        Assert.Equal(5000m - 2000m - 210m, forecast.Net);
    }

    [Fact]
    public void AFixedCostRecordedThisMonthOrDueAnotherMonthOrDeletedIsNotDue()
    {
        var budget = ABudget();
        var recorded = AFixedCost(budget, name: "Rent", amount: 2000m);
        var nextMonth = AFixedCost(budget, name: "Gym", amount: 129m);
        var deleted = AFixedCost(budget, name: "Phone", amount: 50m);
        deleted.ApplyAll(FixedCost.Decide(deleted, budget, new DeleteFixedCost(Guid.NewGuid(), Owner, deleted.Id), Now));
        var entries = new[] { AnExpense(budget, "Food", 310m, On(9, 3)), AccruedOn(recorded, budget, On(10, 1)) };

        var forecast = MonthEndForecast.For(entries,
        [
            new FixedCostDue(recorded, On(10, 20)), new FixedCostDue(nextMonth, On(11, 2)), new FixedCostDue(deleted, On(10, 15))
        ], October, On(10, 10))!;

        Assert.Equal((0m, 0), (forecast.FixedExpensesDue, forecast.FixedDueCount));
        Assert.Equal(2000m, forecast.ExpensesSoFar);
    }

    [Fact]
    public void ThePaceLeavesOutWhatFixedCostsRecorded()
    {
        var budget = ABudget();
        var rent = AFixedCost(budget, name: "Rent", amount: 2000m);
        var entries = new[] { AnExpense(budget, "Food", 310m, On(9, 3)), AccruedOn(rent, budget, On(9, 1)) };

        var forecast = MonthEndForecast.For(entries, [new FixedCostDue(rent, On(10, 20))], October, On(10, 10))!;

        Assert.Equal(210m, forecast.UsualExpensesDue);
        Assert.Equal(2000m, forecast.FixedExpensesDue);
        Assert.Equal(-2210m, forecast.Net);
    }

    [Fact]
    public void IncomeThatUsuallyLandsLaterAndHasNotYetIsExpectedAtItsAverage()
    {
        var budget = ABudget();
        var entries = new[]
        {
            AnIncome(budget, "Salary", 3000m, On(9, 25)),
            AnIncome(budget, "Bonus", 500m, On(9, 5)),
            AnIncome(budget, "Interest", 20m, On(9, 30)),
            AnIncome(budget, "Interest", 20m, On(10, 1)),
            AnExpense(budget, "Food", 310m, On(8, 3))
        };

        var forecast = MonthEndForecast.For(entries, [], October, On(10, 10))!;

        Assert.Equal(1500m, forecast.UsualIncomeDue);
        Assert.Equal(20m + 1500m - 105m, forecast.Net);
    }

    [Fact]
    public void APastMonthAndAMonthWithoutABaselineHaveNoForecast()
    {
        var budget = ABudget();
        var entries = new[] { AnExpense(budget, "Food", 310m, On(9, 3)), AnExpense(budget, "Food", 10m, On(10, 3)) };

        Assert.Null(MonthEndForecast.For(entries, [], new YearMonth(2026, 9), On(10, 10)));
        Assert.Null(MonthEndForecast.For(entries, [], November, On(10, 10)));
        Assert.Null(MonthEndForecast.For([entries[1]], [], October, On(10, 10)));
    }

    [Fact]
    public void OnTheLastDayNoPaceRemains()
    {
        var budget = ABudget();
        var entries = new[] { AnExpense(budget, "Food", 310m, On(9, 3)), AnExpense(budget, "Food", 100m, On(10, 3)) };

        var forecast = MonthEndForecast.For(entries, [], October, On(10, 31))!;

        Assert.Equal((0, 0m), (forecast.RemainingDays, forecast.UsualExpensesDue));
        Assert.Equal(-100m, forecast.Net);
    }

    [Fact]
    public void ThePaceIsRoundedToCents()
    {
        var budget = ABudget();
        var entries = new[] { AnExpense(budget, "Food", 100m, On(9, 3)) };

        var forecast = MonthEndForecast.For(entries, [], October, On(10, 10))!;

        Assert.Equal(67.74m, forecast.UsualExpensesDue);
    }
}
