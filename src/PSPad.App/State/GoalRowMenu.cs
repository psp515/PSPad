using PSPad.Module.Tasks.Goals;

namespace PSPad.App.State;

public static class GoalRowMenu
{
    public static IReadOnlyList<GoalStatus> Statuses(GoalStatus status, bool pastYear, bool phone) =>
        status == GoalStatus.InProgress
            ? pastYear && !phone ? [] : [GoalStatus.NotAchieved]
            : [.. Enum.GetValues<GoalStatus>().Where(other => other != status)];
}
