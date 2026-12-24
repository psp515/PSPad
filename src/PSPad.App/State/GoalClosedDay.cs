namespace PSPad.App.State;

public static class GoalClosedDay
{
    public static DateOnly Of(DateTimeOffset closedAt, TimeZoneInfo zone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(closedAt, zone).DateTime);

    public static string Text(DateOnly day, DateOnly today) =>
        day.ToString(day.Year == today.Year ? "d MMM" : "d MMM yyyy");
}
