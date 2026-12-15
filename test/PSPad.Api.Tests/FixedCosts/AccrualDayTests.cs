using PSPad.Api.FixedCosts;
using PSPad.TestInfrastructure;

namespace PSPad.Api.Tests.FixedCosts;

[UnitTest]
public class AccrualDayTests
{
    static readonly DateTimeOffset LateEvening = new(2026, 12, 1, 23, 30, 0, TimeSpan.Zero);

    [Fact]
    public void TheDayTheTickHappenedWinsWhenItIsRecent()
    {
        Assert.Equal(new DateOnly(2026, 11, 20), AccrualDay.For(new DateOnly(2026, 11, 20), LateEvening, "Europe/Warsaw"));
    }

    [Fact]
    public void ATickDayFromLongAgoFallsBackToTheInstantInTheOwnersZone()
    {
        Assert.Equal(new DateOnly(2026, 12, 2), AccrualDay.For(new DateOnly(2026, 10, 22), LateEvening, "Europe/Warsaw"));
    }

    [Fact]
    public void ATickDayInTheFutureFallsBackToTheInstant()
    {
        Assert.Equal(new DateOnly(2026, 12, 1), AccrualDay.For(new DateOnly(2026, 12, 5), LateEvening, "Etc/UTC"));
    }

    [Fact]
    public void NoTickDayUsesTheInstantInTheOwnersZone()
    {
        Assert.Equal(new DateOnly(2026, 12, 2), AccrualDay.For(null, LateEvening, "Europe/Warsaw"));
    }

    [Fact]
    public void AnUnknownZoneReadsTheInstantInUtc()
    {
        Assert.Equal(new DateOnly(2026, 12, 1), AccrualDay.For(null, LateEvening, "Mars/Olympus"));
        Assert.Equal(new DateOnly(2026, 12, 1), AccrualDay.For(null, LateEvening, null));
    }
}
