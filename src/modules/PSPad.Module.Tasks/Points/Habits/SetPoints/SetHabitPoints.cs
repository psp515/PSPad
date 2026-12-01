using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed record SetHabitPoints(Guid CommandId, Guid UserId, Guid HabitId, int Points) : ICommand;
