using PSPad.Abstractions;
using PSPad.Module.Tasks.Goals;

namespace PSPad.App.State.Search;

public sealed class GoalSearchSource(IDocumentStore<Goal> goals) : ISearchSource
{
    public async Task<IReadOnlyList<SearchEntry>> LoadAsync(SearchScope scope, CancellationToken ct) =>
    [
        .. (await goals.LoadAllAsync(scope.UserId, ct))
            .Where(goal => !goal.Deleted && goal.UserId == scope.UserId)
            .Select(goal => new SearchEntry(
                $"goal-{goal.Id}", SearchHitKind.Goal, goal.Name, "", $"/goals/{goal.Id}",
                finish: goal.Achieved ? SearchFinish.Achieved
                    : goal.NotAchieved ? SearchFinish.NotAchieved
                    : SearchFinish.None))
    ];
}
