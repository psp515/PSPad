using Microsoft.Extensions.Localization;
using MudBlazor;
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

        var changed = goals.Where(goal => goal.Status != status).ToArray();
        var results = await sender.SendManyAsync(change, null, CancellationToken.None);
        bool Accepted(int index) => index < results.Count && results[index].Accepted;
        var undo = restore.Where((_, index) => Accepted(index)).ToArray();
        var names = changed.Where((_, index) => Accepted(index)).Select(goal => goal.Name).ToArray();
        if (undo.Length == 0)
        {
            return;
        }

        snackbar.RemoveByKey(SnackbarKey);
        snackbar.Add(GoalStatusMessage.Of(names, status, text), Severity.Normal, config =>
        {
            config.Icon = Icons.Material.Outlined.TaskAlt;
            config.Action = shared["Undo"];
            config.OnClick = _ => sender.SendManyAsync(undo, null, CancellationToken.None);
        }, SnackbarKey);
    }
}
