using PSPad.App.Resources;
using PSPad.App.State.Investments;
using PSPad.App.Tests.Localization;
using PSPad.Module.Investments.Accounts;
using PSPad.Module.Investments.Reading;
using PSPad.TestInfrastructure;
using static PSPad.App.Tests.State.Investments.Investing;

namespace PSPad.App.Tests.State.Investments;

[UnitTest]
public class TodayFigureTests
{
    static readonly DateOnly Today = new(2026, 10, 30);
    static readonly DateOnly First = new(2026, 9, 1);
    static readonly DateTimeOffset ThisMorning = new(2026, 10, 30, 7, 0, 0, TimeSpan.Zero);

    readonly InMemoryReplica _replica = new();
    readonly StubInvestmentQuotes _quotes = new();
    readonly InvestmentAccount _pln = AnAccount("Main", "PLN");
    readonly InvestmentAccount _usd = AnAccount("Dollars", "USD");

    async Task<InvestmentOverview> OverviewAsync()
    {
        await _replica.SaveAsync(_pln);
        await _replica.SaveAsync(_usd);
        await _replica.SaveAsync(Deposit(_pln, 2_000m, First));
        await _replica.SaveAsync(Buy(_pln, "ACM.PL", 10m, 50m, 500m, First.AddDays(1)));
        await _replica.SaveAsync(Buy(_pln, "BLT.PL", 5m, 100m, 500m, First.AddDays(1)));
        await _replica.SaveAsync(Deposit(_usd, 500m, First));
        await _replica.SaveAsync(Buy(_usd, "XYZ.US", 2m, 100m, 200m, First.AddDays(4)));
        _quotes.PricesByTicker["ACM.PL"] = new PriceHistory("ACM.WA", "PLN", [new DailyClose(Today.AddDays(-1), 60m), new DailyClose(Today, 57m)]);
        _quotes.PricesByTicker["XYZ.US"] = new PriceHistory("XYZ", "USD", [new DailyClose(Today.AddDays(-1), 150m), new DailyClose(Today, 155m)]);
        _quotes.Fetched["ACM.WA"] = ThisMorning;
        _quotes.Fetched["XYZ"] = ThisMorning;
        _quotes.Rates["USD"] = [new DailyRate(First, 4m)];

        return await new InvestmentQuery(_replica, _quotes)
            .LoadAsync(Owner, Today, TimeZoneInfo.Utc, true, false, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task AllAccountsShowTheSignedChangeInPlnWithItsShareAndHowManyPositionsItCovers()
    {
        using var culture = new CultureScope("en-US");
        var overview = await OverviewAsync();

        var figure = TodayFigure.For(overview, null, TestLocalizers.For<InvestmentsStrings>());

        Assert.NotNull(figure);
        Assert.Equal(10m, figure.Change);
        Assert.Equal("+10.00 PLN", figure.Value);
        Assert.Equal("+0.6% · 2 of 3 positions", figure.Meta);
    }

    [Fact]
    public async Task OneAccountShowsItsChangeInItsOwnCurrency()
    {
        using var culture = new CultureScope("en-US");
        var overview = await OverviewAsync();

        var figure = TodayFigure.For(overview, _usd.Id, TestLocalizers.For<InvestmentsStrings>());

        Assert.NotNull(figure);
        Assert.Equal("+10.00 USD", figure.Value);
        Assert.Equal("+3.3%", figure.Meta);
    }

    [Theory]
    [InlineData(0, "−1.7% · 2 of 3 positions")]
    [InlineData(-1, "−5.0% · 1 of 3 positions")]
    public async Task AnUntradedQuoteCountsAsUnchangedOnlyWhenFetchedToday(int fetchedDaysAgo, string meta)
    {
        using var culture = new CultureScope("en-US");
        await OverviewAsync();
        _quotes.PricesByTicker["XYZ.US"] = new PriceHistory("XYZ", "USD", [new DailyClose(Today.AddDays(-1), 150m)]);
        _quotes.Fetched["XYZ"] = ThisMorning.AddDays(fetchedDaysAgo);
        _quotes.Generation++;

        var later = await new InvestmentQuery(_replica, _quotes)
            .LoadAsync(Owner, Today, TimeZoneInfo.Utc, true, false, TestContext.Current.CancellationToken);

        Assert.Equal("−30.00 PLN", TodayFigure.For(later, null, TestLocalizers.For<InvestmentsStrings>())!.Value);
        Assert.Equal(meta, TodayFigure.For(later, null, TestLocalizers.For<InvestmentsStrings>())!.Meta);
    }

    [Fact]
    public async Task APortfolioThatDidNotMoveShowsNoTodayFigure()
    {
        var overview = await OverviewAsync();
        _quotes.PricesByTicker["ACM.PL"] = new PriceHistory("ACM.WA", "PLN", [new DailyClose(Today.AddDays(-1), 60m)]);
        _quotes.PricesByTicker["XYZ.US"] = new PriceHistory("XYZ", "USD", [new DailyClose(Today.AddDays(-1), 150m)]);
        _quotes.Generation++;

        var later = await new InvestmentQuery(_replica, _quotes)
            .LoadAsync(Owner, Today, TimeZoneInfo.Utc, true, false, TestContext.Current.CancellationToken);

        Assert.NotNull(TodayFigure.For(overview, null, TestLocalizers.For<InvestmentsStrings>()));
        Assert.Null(TodayFigure.For(later, null, TestLocalizers.For<InvestmentsStrings>()));
    }
}
