using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed record DeletePointEntry(Guid CommandId, Guid UserId, Guid EntryId) : ICommand;
