using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed class ClosePointsDayHandler(IDocumentStore<PointsDay> days, IDocumentStore<PointEntry> entries, IUnitOfWork work, IClock clock)
    : ICommandHandler<ClosePointsDay>
{
    public async Task<CommandResult> HandleAsync(ClosePointsDay command, CancellationToken ct)
    {
        var existing = await days.LoadAsync(PointIds.Day(command.UserId, command.Day), ct);
        var previous = await days.LoadAsync(PointIds.Day(command.UserId, command.Day.AddDays(-1)), ct);
        previous ??= (await days.LoadAllAsync(command.UserId, ct))
            .Where(candidate => !candidate.Deleted && candidate.Day < command.Day)
            .MaxBy(candidate => candidate.Day);
        var dayEntries = (await entries.LoadAllAsync(command.UserId, ct))
            .Where(entry => entry.Day <= command.Day && (previous is null || entry.Day > previous.Day))
            .ToList();

        var events = PointsDay.Decide(existing, command, clock.UtcNow, previous, dayEntries);
        if (events.Count == 0)
        {
            return CommandResult.Ok();
        }

        var day = existing ?? new PointsDay();
        day.ApplyAll(events);
        work.Stage(day, events);
        await work.CommitAsync(command.CommandId, command.UserId, ct);
        return CommandResult.Ok();
    }
}
