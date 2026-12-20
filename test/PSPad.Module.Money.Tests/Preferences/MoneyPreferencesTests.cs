using PSPad.Abstractions;
using PSPad.Module.Money.Preferences;
using PSPad.TestInfrastructure;

namespace PSPad.Module.Money.Tests.Preferences;

[UnitTest]
public class MoneyPreferencesTests
{
    static readonly Guid User = Guid.Parse("11111111-1111-1111-1111-111111111111");
    static readonly DateTimeOffset Now = new(2026, 10, 9, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void IdForIsStableAndPerUser()
    {
        Assert.Equal(MoneyPreferences.IdFor(User), MoneyPreferences.IdFor(User));
        Assert.NotEqual(MoneyPreferences.IdFor(User), MoneyPreferences.IdFor(Guid.NewGuid()));
        Assert.NotEqual(User, MoneyPreferences.IdFor(User));
    }

    [Fact]
    public void ANewDocumentDefaultsToPln() => Assert.Equal("PLN", new MoneyPreferences().DefaultCurrency);

    [Fact]
    public void SettingCreatesTheDocument()
    {
        var set = Assert.IsType<DefaultCurrencySet>(Assert.Single(
            MoneyPreferences.Decide(null, new SetDefaultCurrency(Guid.NewGuid(), User, "eur"), Now)));

        var preferences = new MoneyPreferences();
        preferences.ApplyAll([set]);

        Assert.Equal(MoneyPreferences.IdFor(User), preferences.Id);
        Assert.Equal(User, preferences.UserId);
        Assert.Equal("EUR", preferences.DefaultCurrency);
    }

    [Fact]
    public void SettingTheSameCurrencyEmitsNothing()
    {
        var preferences = new MoneyPreferences();
        preferences.ApplyAll(MoneyPreferences.Decide(null, new SetDefaultCurrency(Guid.NewGuid(), User, "EUR"), Now));

        Assert.Empty(MoneyPreferences.Decide(preferences, new SetDefaultCurrency(Guid.NewGuid(), User, "eur"), Now));
    }

    [Fact]
    public void AnUnknownCurrencyIsRejected() =>
        Assert.Throws<DomainRejectedException>(
            () => MoneyPreferences.Decide(null, new SetDefaultCurrency(Guid.NewGuid(), User, "XXX"), Now));

    [Fact]
    public void ANewDocumentHasNoHomeBudget() => Assert.Null(new MoneyPreferences().HomeBudgetId);

    [Fact]
    public void SettingTheHomeBudgetCreatesTheDocument()
    {
        var budget = Guid.NewGuid();
        var set = Assert.IsType<HomeBudgetSet>(Assert.Single(
            MoneyPreferences.Decide(null, new SetHomeBudget(Guid.NewGuid(), User, budget), Now)));

        var preferences = new MoneyPreferences();
        preferences.ApplyAll([set]);

        Assert.Equal(MoneyPreferences.IdFor(User), preferences.Id);
        Assert.Equal(User, preferences.UserId);
        Assert.Equal(budget, preferences.HomeBudgetId);
        Assert.Equal("PLN", preferences.DefaultCurrency);
    }

    [Fact]
    public void SettingTheSameHomeBudgetEmitsNothing()
    {
        var budget = Guid.NewGuid();
        var preferences = new MoneyPreferences();
        preferences.ApplyAll(MoneyPreferences.Decide(null, new SetHomeBudget(Guid.NewGuid(), User, budget), Now));

        Assert.Empty(MoneyPreferences.Decide(preferences, new SetHomeBudget(Guid.NewGuid(), User, budget), Now));
    }

    [Fact]
    public void ClearingTheHomeBudgetKeepsTheCurrency()
    {
        var preferences = new MoneyPreferences();
        preferences.ApplyAll(MoneyPreferences.Decide(null, new SetDefaultCurrency(Guid.NewGuid(), User, "EUR"), Now));
        preferences.ApplyAll(MoneyPreferences.Decide(preferences, new SetHomeBudget(Guid.NewGuid(), User, Guid.NewGuid()), Now));

        preferences.ApplyAll(MoneyPreferences.Decide(preferences, new SetHomeBudget(Guid.NewGuid(), User, null), Now));

        Assert.Null(preferences.HomeBudgetId);
        Assert.Equal("EUR", preferences.DefaultCurrency);
    }

    [Fact]
    public void SomebodyElsesPreferencesRejectTheHomeBudget()
    {
        var preferences = new MoneyPreferences();
        preferences.ApplyAll(MoneyPreferences.Decide(null, new SetHomeBudget(Guid.NewGuid(), User, Guid.NewGuid()), Now));

        Assert.Throws<DomainRejectedException>(
            () => MoneyPreferences.Decide(preferences, new SetHomeBudget(Guid.NewGuid(), Guid.NewGuid(), null), Now));
    }
}
