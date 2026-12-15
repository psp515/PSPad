using PSPad.Module.Tasks.Today;

namespace PSPad.Api.FixedCosts;

public static class AccrualDay
{
    public static DateOnly For(DateOnly? on, DateTimeOffset at, string? timeZone)
    {
        var utc = DateOnly.FromDateTime(at.UtcDateTime);
        if (on is { } day && day >= utc.AddDays(-31) && day <= utc.AddDays(1))
        {
            return day;
        }

        return TodayRule.TodayIn(at, ZoneOf(timeZone));
    }

    static TimeZoneInfo ZoneOf(string? id) =>
        id is not null && TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone) ? zone : TimeZoneInfo.Utc;
}
