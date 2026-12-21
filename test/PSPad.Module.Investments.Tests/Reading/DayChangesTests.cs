using PSPad.Module.Investments.Accounts;
using PSPad.Module.Investments.Reading;
using PSPad.TestInfrastructure;
using static PSPad.Module.Investments.Tests.Given;
using static PSPad.Module.Investments.Tests.Reading.Market;

namespace PSPad.Module.Investments.Tests.Reading;

[UnitTest]
public class DayChangesTests
{
    static readonly DateOnly Today = Day(20);
    static readonly DateOnly Yesterday = Day(19);
    static readonly IReadOnlySet<string> AllQuotedToday = new HashSet<string> { "ACME.PL", "BOLT.PL", "ONE.PL", "AAPL.US", "SAP.DE" };

    static PriceHistory Series(string ticker, string currency, params (DateOnly Day, decimal Close)[] closes) =>
        new(ticker, currency, [.. closes.Select(close => new DailyClose(close.Day, close.Close))]);

    static (InvestmentAccount Account, AccountFigures Figures, Dictionary<string, PriceHistory> Prices) Holding(
        string currency, params (string Ticker, decimal Quantity, PriceHistory? Prices)[] holdings)
    {
        var account = AnAccount(currency);
        var operations = holdings
            .SelectMany((holding, index) => new[]
            {
                Deposit(account, 100_000m, Day(1)),
                Buy(account, holding.Ticker, position: $"P{index}", quantity: holding.Quantity, price: 1m, amount: holding.Quantity, Day(2)),
            })
            .ToArray();
        var prices = holdings.Where(holding => holding.Prices is not null)
            .ToDictionary(holding => holding.Ticker, holding => holding.Prices!);
        var fx = Rates(("USD", Day(1), 4m));
        return (account, AccountFigures.For(account, operations, prices, fx, Today, NoMoves), prices);
    }

    static DayChange Of(
        (InvestmentAccount Account, AccountFigures Figures, Dictionary<string, PriceHistory> Prices) holding,
        IReadOnlySet<string>? quotedToday = null) =>
        DayChanges.OfAccount(holding.Figures, holding.Prices, Rates(("USD", Day(1), 4m)), Today, quotedToday ?? AllQuotedToday);

    [Fact]
    public void APositionTradedTodayMovesByTodaysCloseLessYesterdaysTimesItsQuantity()
    {
        var holding = Holding("PLN", ("ACME.PL", 10m, Series("ACME.PL", "PLN", (Day(18), 59m), (Yesterday, 60m), (Today, 57m))));

        var change = Of(holding);

        Assert.Equal(-30m, change.Change);
        Assert.Equal(600m, change.Previous);
        Assert.Equal(-0.05m, change.Share);
        Assert.Equal((1, 1), (change.Counted, change.Open));
        Assert.True(change.Shown);
    }

    [Fact]
    public void APositionNotTradedYetTodayCountsAsUnchangedAtItsValueNow()
    {
        var holding = Holding("PLN",
            ("ACME.PL", 10m, Series("ACME.PL", "PLN", (Yesterday, 60m), (Today, 62m))),
            ("BOLT.PL", 5m, Series("BOLT.PL", "PLN", (Day(18), 90m), (Yesterday, 100m))));

        var change = Of(holding);

        Assert.Equal(20m, change.Change);
        Assert.Equal(1_100m, change.Previous);
        Assert.Equal((2, 2), (change.Counted, change.Open));
    }

    [Fact]
    public void AQuoteNotFetchedTodayIsLeftOutRatherThanReadAsUnchanged()
    {
        var holding = Holding("PLN",
            ("ACME.PL", 10m, Series("ACME.PL", "PLN", (Yesterday, 60m), (Today, 62m))),
            ("BOLT.PL", 5m, Series("BOLT.PL", "PLN", (Yesterday, 100m))));

        var change = Of(holding, new HashSet<string> { "ACME.PL" });

        Assert.Equal(20m, change.Change);
        Assert.Equal(600m, change.Previous);
        Assert.Equal((1, 2), (change.Counted, change.Open));
        Assert.True(change.Shown);
    }

    [Fact]
    public void APositionWithoutAPriceOrWithoutAnEarlierCloseIsLeftOut()
    {
        var holding = Holding("PLN",
            ("ACME.PL", 10m, Series("ACME.PL", "PLN", (Yesterday, 60m), (Today, 61m))),
            ("ONE.PL", 3m, Series("ONE.PL", "PLN", (Today, 40m))),
            ("ZETA.PL", 2m, null));

        var change = Of(holding);

        Assert.Equal(10m, change.Change);
        Assert.Equal((1, 3), (change.Counted, change.Open));
    }

    [Fact]
    public void OnADayNoMarketTradedTheChangeIsHidden()
    {
        var holding = Holding("PLN",
            ("ACME.PL", 10m, Series("ACME.PL", "PLN", (Day(17), 58m), (Day(18), 60m))),
            ("BOLT.PL", 5m, Series("BOLT.PL", "PLN", (Day(18), 100m))));

        var change = Of(holding);

        Assert.Equal(0m, change.Change);
        Assert.Equal(2, change.Counted);
        Assert.False(change.Shown);
    }

    [Fact]
    public void WithNoPositionCountedTheChangeIsHidden()
    {
        var holding = Holding("PLN", ("ZETA.PL", 2m, null));

        var change = Of(holding);

        Assert.Equal((0, 1), (change.Counted, change.Open));
        Assert.Null(change.Share);
        Assert.False(change.Shown);
    }

    [Fact]
    public void AForeignInstrumentMovesInTheAccountCurrencyAndAllAccountsAddUpInPln()
    {
        var dollars = Holding("USD", ("AAPL.US", 10m, Series("AAPL.US", "USD", (Yesterday, 100m), (Today, 102m))));
        var zloty = Holding("PLN", ("ACME.PL", 10m, Series("ACME.PL", "PLN", (Yesterday, 60m), (Today, 57m))));
        var fx = Rates(("USD", Day(1), 4m));

        var inUsd = Of(dollars);
        var total = DayChanges.InPln([(dollars.Figures, inUsd), (zloty.Figures, Of(zloty))], fx, Today);

        Assert.Equal(20m, inUsd.Change);
        Assert.Equal(50m, total.Change);
        Assert.Equal(4_600m, total.Previous);
        Assert.Equal((2, 2), (total.Counted, total.Open));
    }

    [Fact]
    public void AnAccountWithoutARateToPlnIsLeftOutOfAllAccounts()
    {
        var euros = Holding("EUR", ("SAP.DE", 2m, Series("SAP.DE", "EUR", (Yesterday, 100m), (Today, 110m))));
        var zloty = Holding("PLN", ("ACME.PL", 10m, Series("ACME.PL", "PLN", (Yesterday, 60m), (Today, 57m))));
        var fx = Rates(("USD", Day(1), 4m));

        var total = DayChanges.InPln([(euros.Figures, Of(euros)), (zloty.Figures, Of(zloty))], fx, Today);

        Assert.Equal(-30m, total.Change);
        Assert.Equal((1, 2), (total.Counted, total.Open));
    }

    [Fact]
    public void AMinorUnitQuoteIsScaledToItsMajorCurrency()
    {
        var holding = Holding("PLN", ("VOD.UK", 100m, Series("VOD.UK", "GBp", (Yesterday, 70m), (Today, 72m))));
        var fx = Rates(("GBP", Day(1), 5m));

        var change = DayChanges.OfAccount(holding.Figures, holding.Prices, fx, Today, new HashSet<string> { "VOD.UK" });

        Assert.Equal(10m, change.Change);
        Assert.Equal(350m, change.Previous);
    }
}
