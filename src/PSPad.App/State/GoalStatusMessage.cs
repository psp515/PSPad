using Microsoft.Extensions.Localization;
using PSPad.App.Localization;
using PSPad.App.Resources;
using PSPad.Module.Tasks.Goals;

namespace PSPad.App.State;

public static class GoalStatusMessage
{
    public static string Of(IReadOnlyList<string> names, GoalStatus status, IStringLocalizer<GoalsStrings> text) =>
        status switch
        {
            GoalStatus.NotAchieved when names.Count > 1 => text.Plural(names.Count, "MarkedAllNotAchieved"),
            GoalStatus.NotAchieved => text["MarkedNotAchieved", string.Join(", ", names)],
            GoalStatus.Achieved => text["MarkedAchieved", string.Join(", ", names)],
            _ => text["MarkedInProgress", string.Join(", ", names)]
        };
}
