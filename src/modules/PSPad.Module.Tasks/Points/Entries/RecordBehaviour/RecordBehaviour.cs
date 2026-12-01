using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed record RecordBehaviour(Guid CommandId, Guid UserId, Guid EntryId, int Points, DateOnly Day, string Note) : ICommand;
