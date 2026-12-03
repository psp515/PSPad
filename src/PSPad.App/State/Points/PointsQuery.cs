using PSPad.Abstractions;
using PSPad.App.State.Outbox;
using PSPad.Module.Tasks.Points;
using PSPad.Module.Tasks.Tasks;

namespace PSPad.App.State.Points;

public sealed class PointsQuery(
    AppState state,
    IDocumentStore<Habit> habits,
    IDocumentStore<PointsBoard> boards,
    IDocumentStore<PointEntry> entries,
    IDocumentStore<PointsDay> days,
    IDocumentStore<TodoTask> tasks,
    IOutbox outbox)
{
    public async Task<PointsView> LoadAsync(CancellationToken ct = default) =>
        PointsView.From(
            await habits.LoadAllAsync(state.UserId, ct),
            await boards.LoadAsync(PointIds.Board(state.UserId), ct),
            await entries.LoadAllAsync(state.UserId, ct),
            await days.LoadAllAsync(state.UserId, ct),
            await tasks.LoadAllAsync(state.UserId, ct),
            state.Today,
            await outbox.CountAsync() > 0);

    public async Task<IReadOnlyDictionary<Guid, int>> LinkedAsync(CancellationToken ct = default) =>
        (await boards.LoadAsync(PointIds.Board(state.UserId), ct))?.Tasks ?? new Dictionary<Guid, int>();
}
