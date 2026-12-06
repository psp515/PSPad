using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed record UnlinkTaskPoints(Guid CommandId, Guid UserId, Guid TaskId) : ICommand;
