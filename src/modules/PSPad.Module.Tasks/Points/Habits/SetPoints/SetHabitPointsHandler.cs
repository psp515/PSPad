using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed class SetHabitPointsHandler(IDocumentStore<Habit> store, IUnitOfWork work, IClock clock)
    : ICommandHandler<SetHabitPoints>
{
    public async Task<CommandResult> HandleAsync(SetHabitPoints command, CancellationToken ct)
    {
        var habit = await store.LoadAsync(command.HabitId, ct);

        try
        {
            var events = Habit.Decide(habit, command, clock.UtcNow);
            habit!.ApplyAll(events);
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
