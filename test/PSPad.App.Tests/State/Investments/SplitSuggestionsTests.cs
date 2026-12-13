using PSPad.App.State;
using PSPad.App.State.Investments;
using PSPad.Module.Investments.Instruments;
using PSPad.Module.Investments.Operations;
using PSPad.TestInfrastructure;
using static PSPad.App.Tests.State.Investments.Investing;

namespace PSPad.App.Tests.State.Investments;

[UnitTest]
public class SplitSuggestionsTests
{
    static readonly DateOnly SplitDay = new(2026, 10, 20);
    static readonly StockSplit TenForOne = new(SplitDay, 10, 1);

    [Fact]
    public void AYahooSplitAfterABuyIsSuggested()
    {
        var account = AnAccount("XTB", "USD");
        var buy = Buy(account, "SNDK", 0.1m, 1000m, 100m, new DateOnly(2026, 8, 1));

        var suggestions = SplitSuggestions.For(AnInstrument("SNDK", "Sandisk"), [TenForOne], [buy], "SNDK", TimeZoneInfo.Utc);

        Assert.Equal([TenForOne], suggestions);
    }

    [Fact]
    public void ASplitRecordedOnThatDayIsNotSuggestedEvenWithAnotherRatio()
    {
        var account = AnAccount("XTB", "USD");
        var buy = Buy(account, "SNDK", 0.1m, 1000m, 100m, new DateOnly(2026, 8, 1));
        var instrument = With(AnInstrument("SNDK", "Sandisk"), new RecordSplit(Guid.NewGuid(), Owner, "SNDK", SplitDay, 5, 1));

        Assert.Empty(SplitSuggestions.For(instrument, [TenForOne], [buy], "SNDK", TimeZoneInfo.Utc));
    }

    [Fact]
    public void ADismissedSplitIsNotSuggestedButTheSameDayWithAnotherRatioIs()
    {
        var account = AnAccount("XTB", "USD");
        var buy = Buy(account, "SNDK", 0.1m, 1000m, 100m, new DateOnly(2026, 8, 1));
        var instrument = With(AnInstrument("SNDK", "Sandisk"), new DismissSplit(Guid.NewGuid(), Owner, "SNDK", SplitDay, 10, 1));
        var otherRatio = new StockSplit(SplitDay, 3, 1);

        Assert.Empty(SplitSuggestions.For(instrument, [TenForOne], [buy], "SNDK", TimeZoneInfo.Utc));
        Assert.Equal([otherRatio], SplitSuggestions.For(instrument, [otherRatio], [buy], "SNDK", TimeZoneInfo.Utc));
    }

    [Fact]
    public void ASplitOnOrBeforeTheFirstBuyDayIsNotSuggested()
    {
        var account = AnAccount("XTB", "USD");
        var buy = Buy(account, "SNDK", 1m, 95m, 95m, SplitDay);
        var earlier = new StockSplit(SplitDay.AddDays(-30), 2, 1);

        Assert.Empty(SplitSuggestions.For(AnInstrument("SNDK", "Sandisk"), [TenForOne, earlier], [buy], "SNDK", TimeZoneInfo.Utc));
    }

    [Fact]
    public void ADeletedBuyOrAnotherTickersBuyDoesNotCount()
    {
        var account = AnAccount("XTB", "USD");
        var deleted = Deleted(account, Buy(account, "SNDK", 0.1m, 1000m, 100m, new DateOnly(2026, 8, 1)));
        var other = Buy(account, "WDC", 1m, 50m, 50m, new DateOnly(2026, 8, 1));
        var after = Buy(account, "SNDK", 0.5m, 95m, 47.5m, new DateOnly(2026, 10, 25));

        Assert.Empty(SplitSuggestions.For(AnInstrument("SNDK", "Sandisk"), [TenForOne], [deleted, other, after], "SNDK", TimeZoneInfo.Utc));
    }

    [Fact]
    public void TheBuyDayIsTheDayInTheUsersZone()
    {
        var account = AnAccount("XTB", "USD");
        var lateEvening = Buy(account, "SNDK", 0.1m, 1000m, 100m, SplitDay.AddDays(-1));
        var moved = Edited(account, lateEvening, SplitDay.AddDays(-1), new TimeOnly(23, 30));

        Assert.Equal([TenForOne], SplitSuggestions.For(null, [TenForOne], [moved], "SNDK", TimeZoneInfo.Utc));
        Assert.Empty(SplitSuggestions.For(null, [TenForOne], [moved], "SNDK", LocalToday.Zone("Europe/Warsaw")));
    }

    static Instrument With(Instrument instrument, PSPad.Abstractions.ICommand command)
    {
        instrument.ApplyAll(Instrument.Decide(instrument, command, Now));
        return instrument;
    }

    static InvestmentOperation Deleted(PSPad.Module.Investments.Accounts.InvestmentAccount account, InvestmentOperation operation)
    {
        operation.ApplyAll(InvestmentOperation.Decide(operation, account, new DeleteInvestmentOperation(Guid.NewGuid(), Owner, operation.Id), Now));
        return operation;
    }

    static InvestmentOperation Edited(
        PSPad.Module.Investments.Accounts.InvestmentAccount account, InvestmentOperation operation, DateOnly day, TimeOnly time)
    {
        var command = new EditInvestmentOperation(Guid.NewGuid(), Owner, operation.Id, operation.Kind,
            new DateTimeOffset(day.ToDateTime(time), TimeSpan.Zero), operation.Ticker, operation.Quantity, operation.Price,
            operation.Money, operation.PositionId, operation.Note, operation.TransferType, operation.CounterpartyAccountNumber,
            operation.CounterMoney);
        operation.ApplyAll(InvestmentOperation.Decide(operation, account, command, Now));
        return operation;
    }
}
