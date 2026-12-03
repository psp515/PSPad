using PSPad.Abstractions;
using PSPad.Module.Tasks.Lists;
using PSPad.Module.Tasks.Points;

namespace PSPad.Module.Tasks.Tasks;

public sealed class CompleteTaskHandler(
    IDocumentStore<TodoTask> store,
    IDocumentStore<TaskList> lists,
    IDocumentStore<PointsBoard> boards,
    IDocumentStore<PointEntry> entries,
    IUnitOfWork work,
    IClock clock) : ICommandHandler<CompleteTask>
{
    public async Task<CommandResult> HandleAsync(CompleteTask command, CancellationToken ct)
    {
        var task = await store.LoadAsync(command.TaskId, ct);

        try
        {
            var at = clock.UtcNow;
            var access = await lists.AccessAsync(task?.ListId, command.UserId, ct);
            var events = TodoTask.Decide(task, command, at, access);
            task!.ApplyAll(events);
            work.Stage(task, events);
            var board = await boards.LoadAsync(PointIds.Board(command.UserId), ct);
            var entryId = PointIds.TaskEntry(command.UserId, command.TaskId, null);
            var recorded = await entries.LoadAsync(entryId, ct) is not null;
            var pointEvents = TaskPoints.For(board, command.UserId, command.TaskId, null, command.On ?? DateOnly.FromDateTime(at.UtcDateTime), recorded, events, at);
            if (pointEvents.Count > 0)
            {
                var entry = new PointEntry();
                entry.ApplyAll(pointEvents);
                work.Stage(entry, pointEvents);
            }

            await work.CommitAsync(command.CommandId, command.UserId, ct);
            return CommandResult.Ok();
        }
        catch (DomainRejectedException rejection)
        {
            return CommandResult.Rejected(rejection);
        }
    }
}
