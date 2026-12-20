using PSPad.Abstractions;

namespace PSPad.Module.Money.Preferences;

public sealed record SetHomeBudget(Guid CommandId, Guid UserId, Guid? BudgetId) : ICommand;
