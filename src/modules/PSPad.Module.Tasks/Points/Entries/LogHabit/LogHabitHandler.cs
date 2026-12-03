using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed class LogHabitHandler(IDocumentStore<PointEntry> entries, IDocumentStore<Habit> habits, IUnitOfWork work, IClock clock)
    : ICommandHandler<LogHabit>
{
    public async Task<CommandResult> HandleAsync(LogHabit command, CancellationToken ct)
    {
        var existing = await entries.LoadAsync(command.EntryId, ct);
        var habit = await habits.LoadAsync(command.HabitId, ct);

        try
        {
            var events = PointEntry.Decide(existing, command, clock.UtcNow, habit);
            var entry = existing ?? new PointEntry();
            entry.ApplyAll(events);
            work.Stage(entry, events);
            await work.CommitAsync(command.CommandId, command.UserId, ct);
            return CommandResult.Ok();
        }
        catch (DomainRejectedException rejection)
        {
            return CommandResult.Rejected(rejection);
        }
    }
}
