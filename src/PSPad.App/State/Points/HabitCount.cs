using PSPad.Module.Tasks.Points;

namespace PSPad.App.State.Points;

public sealed record HabitCount(Habit Habit, int Today, int Week, int Month);
