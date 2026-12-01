using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed record DeleteHabit(Guid CommandId, Guid UserId, Guid HabitId) : ICommand;
