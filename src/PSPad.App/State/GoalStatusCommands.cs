using PSPad.Abstractions;
using PSPad.Module.Tasks.Goals;

namespace PSPad.App.State;

public static class GoalStatusCommands
{
    public static IReadOnlyList<ICommand> Change(IEnumerable<Goal> goals, GoalStatus status, Guid userId) =>
        [.. goals.Where(goal => goal.Status != status).Select(goal => For(goal.Id, status, userId))];

    public static IReadOnlyList<ICommand> Restore(IEnumerable<Goal> goals, GoalStatus status, Guid userId) =>
        [.. goals.Where(goal => goal.Status != status).Select(goal => For(goal.Id, goal.Status, userId))];

    static ICommand For(Guid goalId, GoalStatus status, Guid userId) => status == GoalStatus.InProgress
        ? new ReopenGoal(Guid.NewGuid(), userId, goalId)
        : new SetGoalStatus(Guid.NewGuid(), userId, goalId, status);
}
