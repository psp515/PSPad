using PSPad.Abstractions;
using PSPad.Module.Investments.Instruments;
using PSPad.TestInfrastructure;
using static PSPad.Module.Investments.Tests.Given;

namespace PSPad.Module.Investments.Tests.Instruments;

[UnitTest]
public class InstrumentSplitTests
{
    static readonly DateOnly Today = DateOnly.FromDateTime(Now.UtcDateTime);

    static Instrument Record(Instrument instrument, DateOnly on, int numerator, int denominator)
    {
        instrument.ApplyAll(Instrument.Decide(instrument,
            new RecordSplit(Guid.NewGuid(), Owner, "ABC.US", on, numerator, denominator), Now));
        return instrument;
    }

    static DomainRejectedException Rejected(Instrument? instrument, ICommand command) =>
        Assert.Throws<DomainRejectedException>(() => Instrument.Decide(instrument, command, Now));

    [Fact]
    public void ASplitIsRecordedOnTheInstrument()
    {
        var instrument = Record(AnInstrument(), new DateOnly(2026, 6, 1), 10, 1);

        var split = Assert.Single(instrument.Splits);
        Assert.Equal(new StockSplit(new DateOnly(2026, 6, 1), 10, 1), split);
        Assert.Equal(10m, split.Factor);
    }

    [Fact]
    public void AReverseSplitHasAFactorBelowOne() =>
        Assert.Equal(0.1m, new StockSplit(Today, 1, 10).Factor);

    [Fact]
    public void SplitsRecordedOutOfOrderAreReadBackByDay()
    {
        var instrument = Record(Record(AnInstrument(), new DateOnly(2026, 8, 1), 2, 1), new DateOnly(2026, 3, 1), 3, 1);

        Assert.Equal([new DateOnly(2026, 3, 1), new DateOnly(2026, 8, 1)], instrument.Splits.Select(split => split.On));
    }

    [Fact]
    public void ASplitOnTheCommandDayIsAllowed() =>
        Assert.Single(Record(AnInstrument(), Today, 2, 1).Splits);

    [Fact]
    public void ASplitOneDayAfterTheCommandDayIsAllowedForZonesAheadOfUtc() =>
        Assert.Single(Record(AnInstrument(), Today.AddDays(1), 2, 1).Splits);

    [Fact]
    public void ASplitTwoDaysAfterTheCommandDayIsRejected() =>
        Assert.Equal("A split can't be in the future.", Rejected(AnInstrument(),
            new RecordSplit(Guid.NewGuid(), Owner, "ABC.US", Today.AddDays(2), 2, 1)).Message);

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-2, 1)]
    [InlineData(1001, 1)]
    [InlineData(1, 1001)]
    [InlineData(3, 3)]
    public void ARatioOutsideTheBoundsOrWithoutChangeIsRejected(int numerator, int denominator)
    {
        const string message = "A split is between 1 and 1000 new shares for 1 to 1000 old ones, and changes the count.";

        Assert.Equal(message, Rejected(AnInstrument(),
            new RecordSplit(Guid.NewGuid(), Owner, "ABC.US", Today, numerator, denominator)).Message);
        Assert.Equal(message, Rejected(AnInstrument(),
            new DismissSplit(Guid.NewGuid(), Owner, "ABC.US", Today, numerator, denominator)).Message);
    }

    [Fact]
    public void TheBoundsThemselvesAreAccepted()
    {
        var instrument = Record(Record(AnInstrument(), new DateOnly(2026, 1, 1), 1000, 1), new DateOnly(2026, 2, 1), 1, 1000);

        Assert.Equal(2, instrument.Splits.Count);
    }

    [Fact]
    public void ADifferentSplitOnTheSameDayIsRejected()
    {
        var instrument = Record(AnInstrument(), Today, 2, 1);

        Assert.Equal("That ticker already has a split on that day.", Rejected(instrument,
            new RecordSplit(Guid.NewGuid(), Owner, "ABC.US", Today, 3, 1)).Message);
    }

    [Fact]
    public void TheSameSplitTwiceChangesNothing() =>
        Assert.Empty(Instrument.Decide(Record(AnInstrument(), Today, 2, 1),
            new RecordSplit(Guid.NewGuid(), Owner, "ABC.US", Today, 2, 1), Now));

    [Fact]
    public void AFifty1stSplitIsRejected()
    {
        var instrument = AnInstrument();
        for (var index = 0; index < Instrument.MaxSplits; index++)
        {
            Record(instrument, Today.AddDays(-index - 1), 2, 1);
        }

        Assert.Equal("A ticker has at most 50 splits.", Rejected(instrument,
            new RecordSplit(Guid.NewGuid(), Owner, "ABC.US", Today, 2, 1)).Message);
    }

    [Fact]
    public void RemovingASplitDropsIt()
    {
        var instrument = Record(AnInstrument(), Today, 2, 1);

        instrument.ApplyAll(Instrument.Decide(instrument, new RemoveSplit(Guid.NewGuid(), Owner, "ABC.US", Today), Now));

        Assert.Empty(instrument.Splits);
    }

    [Fact]
    public void RemovingADayWithoutASplitChangesNothing() =>
        Assert.Empty(Instrument.Decide(AnInstrument(), new RemoveSplit(Guid.NewGuid(), Owner, "ABC.US", Today), Now));

    [Fact]
    public void ADismissedSplitIsRemembered()
    {
        var instrument = AnInstrument();

        instrument.ApplyAll(Instrument.Decide(instrument, new DismissSplit(Guid.NewGuid(), Owner, "ABC.US", Today, 4, 1), Now));

        Assert.Equal(new StockSplit(Today, 4, 1), Assert.Single(instrument.DismissedSplits));
        Assert.Empty(instrument.Splits);
    }

    [Fact]
    public void DismissingTheSameSplitAgainChangesNothing()
    {
        var instrument = AnInstrument();
        instrument.ApplyAll(Instrument.Decide(instrument, new DismissSplit(Guid.NewGuid(), Owner, "ABC.US", Today, 4, 1), Now));

        Assert.Empty(Instrument.Decide(instrument, new DismissSplit(Guid.NewGuid(), Owner, "ABC.US", Today, 4, 1), Now));
    }

    [Fact]
    public void AFifty1stDismissedSplitIsRejected()
    {
        var instrument = AnInstrument();
        for (var index = 0; index < Instrument.MaxSplits; index++)
        {
            instrument.ApplyAll(Instrument.Decide(instrument,
                new DismissSplit(Guid.NewGuid(), Owner, "ABC.US", Today.AddDays(-index - 1), 2, 1), Now));
        }

        Assert.Equal("A ticker has at most 50 dismissed splits.", Rejected(instrument,
            new DismissSplit(Guid.NewGuid(), Owner, "ABC.US", Today, 2, 1)).Message);
    }

    [Fact]
    public void ASplitOnAMissingOrForeignInstrumentIsUnrecoverable()
    {
        foreach (var user in new[] { Owner, Stranger })
        {
            ICommand[] commands =
            [
                new RecordSplit(Guid.NewGuid(), user, "ABC.US", Today, 2, 1),
                new RemoveSplit(Guid.NewGuid(), user, "ABC.US", Today),
                new DismissSplit(Guid.NewGuid(), user, "ABC.US", Today, 2, 1)
            ];

            foreach (var command in commands)
            {
                var instrument = user == Owner ? null : AnInstrument();
                var rejection = Rejected(instrument, command);
                Assert.Equal("That instrument does not exist.", rejection.Message);
                Assert.True(rejection.Unrecoverable);
            }
        }
    }
}
