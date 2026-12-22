using PSPad.Abstractions;
using PSPad.Module.Tasks.Points;

namespace PSPad.App.State.Search;

public sealed class HabitSearchSource(IDocumentStore<Habit> habits) : ISearchSource
{
    const string HabitsPath = "/habits";

    public async Task<IReadOnlyList<SearchEntry>> LoadAsync(SearchScope scope, CancellationToken ct) =>
    [
        .. (await habits.LoadAllAsync(scope.UserId, ct))
            .Where(habit => !habit.Deleted && habit.UserId == scope.UserId)
            .Select(habit => new SearchEntry($"habit-{habit.Id}", SearchHitKind.Habit, habit.Name, "", HabitsPath))
    ];
}
