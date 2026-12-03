using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed record CreateHabit(Guid CommandId, Guid UserId, Guid HabitId, string Name, int Points, bool ShowOnMyDay) : ICommand;
