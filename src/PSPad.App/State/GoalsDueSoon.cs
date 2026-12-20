using PSPad.Module.Tasks.Goals;

namespace PSPad.App.State;

public static class GoalsDueSoon
{
    public static IReadOnlyList<Goal> Pick(IEnumerable<Goal> goals, int limit = 3) =>
    [
        .. goals
            .Where(goal => !goal.Deleted && goal.Status == GoalStatus.InProgress && goal.DueOn is not null)
            .OrderBy(goal => goal.DueOn)
            .ThenBy(goal => goal.Name, StringComparer.CurrentCulture)
            .Take(limit),
    ];
}
