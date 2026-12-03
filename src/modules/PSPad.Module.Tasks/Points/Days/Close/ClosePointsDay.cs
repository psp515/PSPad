using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed record ClosePointsDay(Guid CommandId, Guid UserId, DateOnly Day) : IServerOnlyCommand;
