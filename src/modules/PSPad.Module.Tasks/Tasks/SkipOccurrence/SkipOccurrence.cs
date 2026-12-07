using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Tasks;

public sealed record SkipOccurrence(
    Guid CommandId, Guid UserId, Guid TaskId, DateOnly Day, bool Skipped) : ICommand;
