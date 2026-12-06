using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed class CreateHabitHandler(IDocumentStore<Habit> store, IUnitOfWork work, IClock clock)
    : ICommandHandler<CreateHabit>
{
    public async Task<CommandResult> HandleAsync(CreateHabit command, CancellationToken ct)
    {
        var existing = await store.LoadAsync(command.HabitId, ct);

        try
        {
            var events = Habit.Decide(existing, command, clock.UtcNow);
            var habit = existing ?? new Habit();
            habit.ApplyAll(events);
            work.Stage(habit, events);
            await work.CommitAsync(command.CommandId, command.UserId, ct);
            return CommandResult.Ok();
        }
        catch (DomainRejectedException rejection)
        {
            return CommandResult.Rejected(rejection);
        }
    }
}
