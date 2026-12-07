using PSPad.Module.Tasks.Tasks;

namespace PSPad.App.State;

public static class SkipChoice
{
    public static SkipAction For(TodoTask task, DateOnly today) =>
        task.SkippedDays.Contains(today) ? SkipAction.Undo
        : task.OpenOn(today) ? SkipAction.Skip
        : SkipAction.None;
}
