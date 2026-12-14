using PSPad.Module.Investments.Instruments;
using PSPad.Module.Investments.Operations;
using PSPad.Module.Investments.Reading;
using PSPad.TestInfrastructure;
using static PSPad.Module.Investments.Tests.Given;
using static PSPad.Module.Investments.Tests.Reading.Market;

namespace PSPad.Module.Investments.Tests.Reading;

[UnitTest]
public class SplitAdjustmentTests
{
    const string Sndk = "SNDK.US";

    static readonly DateOnly SplitDay = Day(10);

    static readonly TimeZoneInfo PlusOne =
        TimeZoneInfo.CreateCustomTimeZone("Plus one", TimeSpan.FromHours(1), "Plus one", "Plus one");

    static Instrument WithSplits(string ticker, params (DateOnly On, int Numerator, int Denominator)[] splits)
    {
        var instrument = AnInstrument(ticker);
        foreach (var (on, numerator, denominator) in splits)
        {
            instrument.ApplyAll(Instrument.Decide(instrument,
                new RecordSplit(Guid.NewGuid(), Owner, ticker, on, numerator, denominator), Now));
        }

        return instrument;
    }

    static Instrument TenForOne() => WithSplits(Sndk, (SplitDay, 10, 1));

    [Fact]
    public void ABuyBeforeAForwardSplitIsReadInPostSplitShares()
    {
        var buy = Buy(AnAccount(), Sndk, "A", quantity: 0.1m, price: 1000m, amount: 100m, Day(1));

        var adjusted = Assert.Single(SplitAdjustment.Apply([buy], [TenForOne()], Utc));

        Assert.Equal(1m, adjusted.Quantity);
        Assert.Equal(100m, adjusted.Price);
        Assert.Equal(100m, adjusted.Money.Amount);
        Assert.Equal(buy.Id, adjusted.Id);
        Assert.Equal(0.1m, buy.Quantity);
        Assert.Equal(1000m, buy.Price);
    }

    [Fact]
    public void CancellingSplitsNeitherOverflowNorChangeTheOperation()
    {
        var splits = Enumerable.Range(0, 12)
            .Select(index => (Day(10 + index), index % 2 == 0 ? 1000 : 1, index % 2 == 0 ? 1 : 1000))
            .ToArray();
        var buy = Buy(AnAccount(), Sndk, "A", quantity: 7m, price: 123.45m, amount: 864.15m, Day(1));

        var adjusted = Assert.Single(SplitAdjustment.Apply([buy], [WithSplits(Sndk, splits)], Utc));

        Assert.Equal(7m, adjusted.Quantity);
        Assert.Equal(123.45m, adjusted.Price);
    }

    [Fact]
    public void ManyRepeatedSplitsStayExact()
    {
        var splits = Enumerable.Range(0, 10).Select(index => (Day(10 + index), 10, 1)).ToArray();
        var buy = Buy(AnAccount(), Sndk, "A", quantity: 1m, price: 1_000_000_000m, amount: 1m, Day(1));

        var adjusted = Assert.Single(SplitAdjustment.Apply([buy], [WithSplits(Sndk, splits)], Utc));

        Assert.Equal(10_000_000_000m, adjusted.Quantity);
        Assert.Equal(0.1m, adjusted.Price);
    }

    [Fact]
    public void AReverseSplitShrinksTheQuantityAndRaisesThePrice()
    {
        var sell = Sell(AnAccount(), Sndk, "A", quantity: 30m, price: 2m, amount: 60m, Day(1));

        var adjusted = Assert.Single(SplitAdjustment.Apply([sell], [WithSplits(Sndk, (SplitDay, 1, 10))], Utc));

        Assert.Equal(3m, adjusted.Quantity);
        Assert.Equal(20m, adjusted.Price);
        Assert.Equal(60m, adjusted.Money.Amount);
    }

    [Fact]
    public void AOneForThreeReverseSplitOfThreeSharesGivesExactlyOneShare()
    {
        var buy = Buy(AnAccount(), Sndk, "A", quantity: 3m, price: 10m, amount: 30m, Day(1));

        var adjusted = Assert.Single(SplitAdjustment.Apply([buy], [WithSplits(Sndk, (SplitDay, 1, 3))], Utc));

        Assert.Equal(1m, adjusted.Quantity);
        Assert.Equal(30m, adjusted.Price);
    }

    [Fact]
    public void APriceIsRoundedToTheOperationsDecimals()
    {
        var buy = Buy(AnAccount(), Sndk, "A", quantity: 1m, price: 100m, amount: 100m, Day(1));

        var adjusted = Assert.Single(SplitAdjustment.Apply([buy], [WithSplits(Sndk, (SplitDay, 3, 1))], Utc));

        Assert.Equal(3m, adjusted.Quantity);
        Assert.Equal(33.33333333m, adjusted.Price);
    }

    [Fact]
    public void TwoLaterSplitsCompound()
    {
        var received = Received(AnAccount(), Sndk, "A", quantity: 1m, price: 600m, amount: 0m, Day(1));
        var instrument = WithSplits(Sndk, (SplitDay, 2, 1), (Day(20), 3, 1));

        var adjusted = Assert.Single(SplitAdjustment.Apply([received], [instrument], Utc));

        Assert.Equal(6m, adjusted.Quantity);
        Assert.Equal(100m, adjusted.Price);
    }

    [Fact]
    public void OnlyTheSplitsAfterTheOperationsDayCount()
    {
        var buy = Buy(AnAccount(), Sndk, "A", quantity: 1m, price: 300m, amount: 300m, Day(15));
        var instrument = WithSplits(Sndk, (SplitDay, 2, 1), (Day(20), 3, 1));

        var adjusted = Assert.Single(SplitAdjustment.Apply([buy], [instrument], Utc));

        Assert.Equal(3m, adjusted.Quantity);
        Assert.Equal(100m, adjusted.Price);
    }

    [Fact]
    public void OperationsOnOrAfterTheSplitDayAreTheSameInstances()
    {
        var account = AnAccount();
        var onTheDay = Buy(account, Sndk, "A", quantity: 1m, price: 100m, amount: 100m, SplitDay);
        var after = Sell(account, Sndk, "A", quantity: 1m, price: 110m, amount: 110m, Day(11));

        var adjusted = SplitAdjustment.Apply([onTheDay, after], [TenForOne()], Utc);

        Assert.Same(onTheDay, adjusted[0]);
        Assert.Same(after, adjusted[1]);
    }

    [Fact]
    public void AnotherTickerIsUntouched()
    {
        var other = Buy(AnAccount(), "ABC.US", "A", quantity: 1m, price: 100m, amount: 100m, Day(1));

        Assert.Same(other, Assert.Single(SplitAdjustment.Apply([other], [TenForOne()], Utc)));
    }

    [Fact]
    public void CashOperationsOfTheTickerAreUntouched()
    {
        var account = AnAccount();
        var deposit = Deposit(account, 500m, Day(1));
        var dividend = Dividend(account, Sndk, 5m, Day(2));

        var adjusted = SplitAdjustment.Apply([deposit, dividend], [TenForOne()], Utc);

        Assert.Same(deposit, adjusted[0]);
        Assert.Same(dividend, adjusted[1]);
    }

    [Fact]
    public void ADeletedOperationPassesThroughUntouched()
    {
        var account = AnAccount();
        var deleted = Delete(Buy(account, Sndk, "A", quantity: 0.1m, price: 1000m, amount: 100m, Day(1)), account);

        Assert.Same(deleted, Assert.Single(SplitAdjustment.Apply([deleted], [TenForOne()], Utc)));
    }

    [Fact]
    public void TheOperationsDayIsTakenInTheUsersZone()
    {
        var lateEvening = new DateTimeOffset(SplitDay.AddDays(-1).ToDateTime(new TimeOnly(23, 30)), TimeSpan.Zero);
        var buy = BuyAt(AnAccount(), Sndk, quantity: 1m, price: 100m, lateEvening);

        Assert.Same(buy, Assert.Single(SplitAdjustment.Apply([buy], [TenForOne()], PlusOne)));
        Assert.Equal(10m, Assert.Single(SplitAdjustment.Apply([buy], [TenForOne()], Utc)).Quantity);
    }

    [Fact]
    public void BuysAcrossASplitFormOneLotValuedAtTheClose()
    {
        var account = AnAccount();
        var operations = new[]
        {
            Deposit(account, 200m, Day(1)),
            Buy(account, Sndk, "A", quantity: 0.1m, price: 1000m, amount: 100m, Day(2)),
            Buy(account, Sndk, "A", quantity: 0.5m, price: 95m, amount: 47.5m, Day(12)),
        };

        var adjusted = SplitAdjustment.Apply(operations, [TenForOne()], Utc);
        var figures = AccountFigures.For(account, adjusted, Prices((Sndk, "PLN", (Day(20), 100m))), PlnOnly, Day(20), NoMoves);

        var lot = Assert.Single(Lots.Of(adjusted).Open);
        Assert.Equal(1.5m, lot.Quantity);
        Assert.Equal(147.5m, lot.Cost);
        var position = Assert.Single(figures.Positions);
        Assert.Equal(1.5m, position.Quantity);
        Assert.Equal(150m, position.Value);
    }
}
