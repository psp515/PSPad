using PSPad.App.Components.Investments;
using PSPad.App.Resources;
using PSPad.App.Tests.Localization;
using PSPad.App.Tests.State;
using PSPad.Module.Investments.Reading;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.Components.Investments;

[UnitTest]
public class InvestmentBreakdownTests
{
    static AccountFigures AnAccount(
        string currency, decimal? averageRate = null, decimal? plnSpent = null, decimal movedIn = 0m, decimal movedOut = 0m) =>
        new(Guid.NewGuid(), currency, PutIn: 1500m, TakenOut: 300m, MovedIn: movedIn, MovedOut: movedOut, Cash: 0m, PositionsValue: 0m, Value: 0m, TotalProfit: 0m,
            RealizedGains: 60m, RealizedLosses: -50m, Unrealized: 2m, DividendsNet: 90m, PassiveIncome: 98m, Fees: 5m,
            averageRate, plnSpent, []);

    static Dictionary<string, string> Texts(IEnumerable<BreakdownRow> rows) => rows.ToDictionary(row => row.Label, row => row.Text);

    [Fact]
    public void AnAccountShowsWhatWentInAndOutTheNettedRealizedResultAndDividendsNet()
    {
        using var culture = new CultureScope("en-US");

        var rows = Texts(InvestmentBreakdown.For(AnAccount("PLN"), TestLocalizers.For<InvestmentsStrings>()));

        Assert.Equal("1,500.00 PLN", rows["Put in"]);
        Assert.Equal("300.00 PLN", rows["Taken out"]);
        Assert.Equal("+10.00 PLN", rows["Realized result"]);
        Assert.Equal("+90.00 PLN", rows["Dividends net"]);
        Assert.Equal("−5.00 PLN", rows["Fees"]);
        Assert.DoesNotContain("Average rate", rows.Keys);
        Assert.DoesNotContain("Moved in", rows.Keys);
        Assert.DoesNotContain("Moved out", rows.Keys);
    }

    [Fact]
    public void TheRealizedResultCarriesItsGainsAndLossesAsOneMetaLineInsteadOfTwoMoreRows()
    {
        using var culture = new CultureScope("en-US");

        var rows = InvestmentBreakdown.For(AnAccount("PLN"), TestLocalizers.For<InvestmentsStrings>());

        Assert.Equal("gains +60.00 · losses −50.00", rows.Single(row => row.Label == "Realized result").Meta);
        Assert.DoesNotContain(rows, row => row.Label is "Realized gains" or "Realized losses");
    }

    [Fact]
    public void TheResultRowsLeadAndTheRestWaitBehindShowAll()
    {
        using var culture = new CultureScope("en-US");

        var rows = InvestmentBreakdown.For(AnAccount("USD", 3.65m, 7300m, movedIn: 50m), TestLocalizers.For<InvestmentsStrings>());

        Assert.Equal(["Unrealized", "Realized result", "Dividends net", "Fees"],
            rows.Where(row => row.Lead).Select(row => row.Label));
        Assert.Equal(["Unrealized", "Realized result", "Dividends net", "Fees"], rows.Take(4).Select(row => row.Label));
        Assert.Contains(rows, row => !row.Lead && row.Label == "Put in");
        Assert.Contains(rows, row => !row.Lead && row.Label == "Moved in");
        Assert.Contains(rows, row => !row.Lead && row.Label == "Average rate");
    }

    [Fact]
    public void OnlySignedResultsCarryAToneAndWhatWentInStaysNeutral()
    {
        using var culture = new CultureScope("en-US");

        var rows = InvestmentBreakdown.For(AnAccount("PLN"), TestLocalizers.For<InvestmentsStrings>());

        Assert.True(rows.Single(row => row.Label == "Dividends net").Signed);
        Assert.False(rows.Single(row => row.Label == "Put in").Signed);
    }

    [Fact]
    public void MovesBetweenOwnAccountsShowOnlyWhenThereAreAny()
    {
        using var culture = new CultureScope("en-US");

        var rows = Texts(InvestmentBreakdown.For(AnAccount("PLN", movedIn: 50m, movedOut: 4200m),
            TestLocalizers.For<InvestmentsStrings>()));

        Assert.Equal("50.00 PLN", rows["Moved in"]);
        Assert.Equal("4,200.00 PLN", rows["Moved out"]);
    }

    [Fact]
    public void ACurrencyAccountShowsTheAverageRateAndThePlnSpentOnIt()
    {
        using var culture = new CultureScope("en-US");

        var rows = Texts(InvestmentBreakdown.For(AnAccount("USD", 3.65123m, 7300m), TestLocalizers.For<InvestmentsStrings>()));

        Assert.Equal("1 USD = 3.6512 PLN", rows["Average rate"]);
        Assert.Equal("7,300.00 PLN", rows["PLN spent on USD"]);
    }

    [Fact]
    public void AllAccountsShowTheCurrencyDifferenceInPln()
    {
        using var culture = new CultureScope("en-US");
        var portfolio = new PortfolioFigures(ValuePln: 0m, CashPln: 0m, PutInPln: 2000m, TakenOutPln: 0m, MovedInPln: 0m, MovedOutPln: 0m,
            TotalProfitPln: 0m,
            RealizedGainsPln: 0m, RealizedLossesPln: -20m, UnrealizedPln: 0m, DividendsNetPln: 0m, PassiveIncomePln: 0m,
            FeesPln: 0m, CurrencyDifferencePln: 12.5m, MissingRates: false);

        var rows = Texts(InvestmentBreakdown.For(portfolio, TestLocalizers.For<InvestmentsStrings>()));

        Assert.Equal("2,000.00 PLN", rows["Put in"]);
        Assert.Equal("−20.00 PLN", rows["Realized result"]);
        Assert.Equal("+12.50 PLN", rows["Currency difference"]);
    }

    [Fact]
    public void PolishLabelsExistForEveryRow()
    {
        using var culture = new CultureScope("pl-PL");

        var rows = InvestmentBreakdown.For(AnAccount("USD", 3.65m, 7300m), TestLocalizers.For<InvestmentsStrings>());

        Assert.Contains(rows, row => row.Label == "Wpłacono");
        Assert.Contains(rows, row => row.Text == "1 USD = 3,6500 PLN");
        Assert.StartsWith("zyski ", rows.Single(row => row.Key == "realized").Meta);
    }
}
