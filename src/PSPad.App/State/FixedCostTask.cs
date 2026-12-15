using PSPad.App.State.Points;
using PSPad.Module.Tasks.Lists;
using PSPad.Module.Tasks.Tasks;

namespace PSPad.App.State;

public static class FixedCostTask
{
    public static TodoTask? Selected(
        Guid? ownTaskId,
        Guid? presetTaskId,
        IReadOnlyList<LinkCandidate> candidates,
        IReadOnlyList<TodoTask> tasks,
        IReadOnlyList<TaskList> lists)
    {
        var wanted = ownTaskId ?? presetTaskId;
        var candidate = candidates.FirstOrDefault(choice => choice.Task.Id == wanted)?.Task;

        if (candidate is not null || ownTaskId is null)
        {
            return candidate;
        }

        var liveLists = lists.Where(list => !list.Deleted).Select(list => list.Id).ToHashSet();
        return tasks.FirstOrDefault(task => task.Id == ownTaskId && !task.Deleted && liveLists.Contains(task.ListId));
    }
}
