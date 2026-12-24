using Microsoft.Extensions.Localization;
using MudBlazor;
using PSPad.App.Localization;
using PSPad.App.Resources;
using PSPad.App.State.Dispatch;
using PSPad.Module.Tasks.Goals;

namespace PSPad.App.State;

public sealed class GoalStatusUndo(
    CommandSender sender,
    AppState state,
    ISnackbar snackbar,
    IStringLocalizer<GoalsStrings> text,
    IStringLocalizer<SharedStrings> shared)
{
    const string SnackbarKey = "goal-status";

    public Task SetAsync(Goal goal, GoalStatus status) => SetAsync([goal], status);

    public async Task SetAsync(IReadOnlyList<Goal> goals, GoalStatus status)
    {
        var change = GoalStatusCommands.Change(goals, status, state.UserId);
        var restore = GoalStatusCommands.Restore(goals, status, state.UserId);
        if (change.Count == 0)
        {
            return;
        }

        var results = await sender.SendManyAsync(change, null, CancellationToken.None);
        var undo = restore.Where((_, index) => index < results.Count && results[index].Accepted).ToArray();
        if (undo.Length == 0)
        {
            return;
        }

        snackbar.RemoveByKey(SnackbarKey);
        snackbar.Add(Message(status, undo.Length), Severity.Normal, config =>
        {
            config.Action = shared["Undo"];
            config.OnClick = _ => sender.SendManyAsync(undo, null, CancellationToken.None);
        }, SnackbarKey);
    }

    string Message(GoalStatus status, int count) => status switch
    {
        GoalStatus.NotAchieved when count > 1 => text.Plural(count, "MarkedAllNotAchieved"),
        GoalStatus.NotAchieved => text["MarkedNotAchieved"],
        GoalStatus.Achieved => text["MarkedAchieved"],
        _ => text["MarkedInProgress"]
    };
}
