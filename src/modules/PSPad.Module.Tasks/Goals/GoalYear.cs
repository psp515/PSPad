using PSPad.Module.Tasks.Today;

namespace PSPad.Module.Tasks.Goals;

public static class GoalYear
{
    public static int Of(Goal goal, TimeZoneInfo zone, DateOnly today) =>
        goal.DueOn?.Year
        ?? (goal.CreatedAt is { } created ? TodayRule.TodayIn(created, zone).Year : today.Year);

    public static IReadOnlyList<int> Years(IEnumerable<Goal> goals, TimeZoneInfo zone, DateOnly today) =>
        [.. goals.Where(goal => !goal.Deleted)
            .Select(goal => Of(goal, zone, today))
            .Append(today.Year)
            .Append(today.Year + 1)
            .Distinct()
            .Order()];
}
