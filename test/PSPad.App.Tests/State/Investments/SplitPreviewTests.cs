using PSPad.App.State.Investments;
using PSPad.TestInfrastructure;
using static PSPad.App.Tests.State.Investments.Investing;

namespace PSPad.App.Tests.State.Investments;

[UnitTest]
public class SplitPreviewTests
{
    static readonly DateOnly SplitDay = new(2026, 10, 20);

    [Fact]
    public void TheFirstBuyBeforeTheDayShowsItsSharesAndPriceAfterTheSplit()
    {
        var account = AnAccount("XTB", "USD");
        var later = Buy(account, "SNDK", 0.3m, 900m, 270m, new DateOnly(2026, 9, 1));
        var first = Buy(account, "SNDK", 0.1m, 1000m, 100m, new DateOnly(2026, 8, 1));
        var other = Buy(account, "WDC", 2m, 50m, 100m, new DateOnly(2026, 7, 1));

        var preview = SplitPreview.For([later, other, first], "SNDK", SplitDay, 10, 1, TimeZoneInfo.Utc);

        Assert.Equal(new SplitPreview(0.1m, 1000m, 1m, 100m), preview);
    }

    [Fact]
    public void AReverseSplitDividesTheShares()
    {
        var account = AnAccount("XTB", "USD");
        var buy = Buy(account, "SNDK", 20m, 5m, 100m, new DateOnly(2026, 8, 1));

        var preview = SplitPreview.For([buy], "SNDK", SplitDay, 1, 10, TimeZoneInfo.Utc);

        Assert.Equal(new SplitPreview(20m, 5m, 2m, 50m), preview);
    }

    [Fact]
    public void NothingBeforeTheDayOrAnInvalidRatioGivesNoPreview()
    {
        var account = AnAccount("XTB", "USD");
        var onTheDay = Buy(account, "SNDK", 1m, 95m, 95m, SplitDay);
        var before = Buy(account, "SNDK", 1m, 95m, 95m, new DateOnly(2026, 8, 1));

        Assert.Null(SplitPreview.For([onTheDay], "SNDK", SplitDay, 10, 1, TimeZoneInfo.Utc));
        Assert.Null(SplitPreview.For([before], "SNDK", SplitDay, 0, 1, TimeZoneInfo.Utc));
    }
}
