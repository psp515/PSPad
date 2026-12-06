using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed record LinkTaskPoints(Guid CommandId, Guid UserId, Guid TaskId, int Points) : ICommand;
