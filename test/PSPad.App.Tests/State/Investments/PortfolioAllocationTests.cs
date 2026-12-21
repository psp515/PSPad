using PSPad.App.State.Investments;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State.Investments;

[UnitTest]
public class PortfolioAllocationTests
{
    [Fact]
    public void HoldingsShareOneHundredPercentLargestFirstWithOneSlicePerTicker()
    {
        var slices = PortfolioAllocation.For([("CDR", 100m), ("VWCE", 300m), ("CDR", 100m), ("PKN", 500m)]);

        Assert.Equal(["PKN", "VWCE", "CDR"], slices.Select(slice => slice.Ticker));
        Assert.Equal([0.5m, 0.3m, 0.2m], slices.Select(slice => slice.Share));
    }

    [Fact]
    public void HoldingsWithoutValueTakeNoSlice()
    {
        var slices = PortfolioAllocation.For([("ACM", 100m), ("BLT", 0m), ("OLD", -5m)]);

        var only = Assert.Single(slices);
        Assert.Equal("ACM", only.Ticker);
        Assert.Equal(1m, only.Share);
    }

    [Fact]
    public void MoreThanSixHoldingsKeepTheFiveLargestAndGatherTheRestAsOther()
    {
        var slices = PortfolioAllocation.For([.. Enumerable.Range(1, 8).Select(index => ($"T{index}", (decimal)index))]);

        Assert.Equal(6, slices.Count);
        Assert.Equal(["T8", "T7", "T6", "T5", "T4", null], slices.Select(slice => slice.Ticker));
        Assert.Equal(6m, slices[^1].Value);
    }

    [Fact]
    public void SixHoldingsAllKeepTheirOwnSlice()
    {
        var slices = PortfolioAllocation.For([.. Enumerable.Range(1, 6).Select(index => ($"T{index}", (decimal)index))]);

        Assert.DoesNotContain(slices, slice => slice.Ticker is null);
    }

    [Fact]
    public void NothingHeldMeansNoSlices() => Assert.Empty(PortfolioAllocation.For([]));
}
