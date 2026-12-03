using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed record ShowHabitOnMyDay(Guid CommandId, Guid UserId, Guid HabitId, bool Show) : ICommand;
