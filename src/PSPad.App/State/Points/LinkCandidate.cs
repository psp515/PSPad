using PSPad.Module.Tasks.Tasks;

namespace PSPad.App.State.Points;

public sealed record LinkCandidate(TodoTask Task, string Path, bool DueToday, bool Repeats, int? Linked);
