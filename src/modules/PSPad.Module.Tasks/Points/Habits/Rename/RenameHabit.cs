using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed record RenameHabit(Guid CommandId, Guid UserId, Guid HabitId, string Name) : ICommand;
