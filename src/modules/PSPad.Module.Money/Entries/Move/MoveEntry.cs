using PSPad.Abstractions;

namespace PSPad.Module.Money.Entries;

public sealed record MoveEntry(Guid CommandId, Guid UserId, Guid EntryId, Guid ToBudgetId, Guid NewEntryId) : ICommand;
