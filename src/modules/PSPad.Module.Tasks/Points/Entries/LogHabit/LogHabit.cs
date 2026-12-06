using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed record LogHabit(Guid CommandId, Guid UserId, Guid EntryId, Guid HabitId, DateOnly Day) : ICommand;
