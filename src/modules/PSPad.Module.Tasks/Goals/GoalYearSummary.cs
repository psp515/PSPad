namespace PSPad.Module.Tasks.Goals;

public sealed record GoalYearSummary(int Achieved, int NotAchieved, int InProgress)
{
    public int Total => Achieved + NotAchieved + InProgress;

    public static GoalYearSummary For(IEnumerable<Goal> goals, int year, TimeZoneInfo zone, DateOnly today)
    {
        var inYear = goals.Where(goal => !goal.Deleted && GoalYear.Of(goal, zone, today) == year).ToArray();
        return new GoalYearSummary(
            inYear.Count(goal => goal.Status == GoalStatus.Achieved),
            inYear.Count(goal => goal.Status == GoalStatus.NotAchieved),
            inYear.Count(goal => goal.Status == GoalStatus.InProgress));
    }
}
