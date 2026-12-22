using System.Text.Json.Serialization;
using PSPad.Abstractions;
using PSPad.Module.Money.Budgets;
using PSPad.Module.Money.Values;

namespace PSPad.Module.Money.Entries;

public sealed class MoneyEntry : Aggregate
{
    public const int MaxNameLength = ContentLimits.Name;

    public const int MaxNoteLength = ContentLimits.FieldValue;

    [JsonInclude]
    public Guid BudgetId { get; private set; }

    [JsonInclude]
    public CategoryKind Kind { get; private set; }

    [JsonInclude]
    public string Name { get; private set; } = "";

    [JsonInclude]
    public string Category { get; private set; } = "";

    [JsonInclude]
    public Money Money { get; private set; } = default!;

    [JsonInclude]
    public DateOnly Date { get; private set; }

    [JsonInclude]
    public string? Note { get; private set; }

    [JsonInclude]
    public DateTimeOffset RecordedAt { get; private set; }

    [JsonInclude]
    public Guid? ReturnOf { get; private set; }

    [JsonInclude]
    public Guid? FixedCostId { get; private set; }

    [JsonIgnore]
    public bool IsReturn => ReturnOf is not null;

    [JsonIgnore]
    public decimal SignedPln => IsReturn ? -Money.InPln : Money.InPln;

    public bool Uses(CategoryKind kind, string category) =>
        !Deleted && Kind == kind && string.Equals(Category, category.Trim(), StringComparison.OrdinalIgnoreCase);

    public static IReadOnlyList<DomainEvent> Relabel(MoneyEntry entry, string category, DateTimeOffset at) =>
        entry.Category == category ? [] : [new MoneyEntryRecategorised(entry.Id, entry.UserId, at, category)];

    public static IReadOnlyList<DomainEvent> Decide(MoneyEntry? entry, Budget? budget, ICommand command, DateTimeOffset at)
    {
        switch (command)
        {
            case RecordExpense expense:
                var expenseBudget = BudgetAccess.Writable(BudgetAccess.To(budget, expense.UserId));
                RequireNew(entry);
                return [new ExpenseRecorded(expense.EntryId, expenseBudget.UserId, at, expenseBudget.Id,
                    RequireName(expense.Name), CategoryName.Resolve(expenseBudget.ExpenseCategories, expense.Category),
                    Money.Require(expense.Money, expense.Date), expense.Date, NoteOf(expense.Note))];

            case RecordIncome income:
                var incomeBudget = BudgetAccess.Writable(BudgetAccess.To(budget, income.UserId));
                RequireNew(entry);
                return [new IncomeRecorded(income.EntryId, incomeBudget.UserId, at, incomeBudget.Id,
                    RequireName(income.Name), CategoryName.Resolve(incomeBudget.IncomeCategories, income.Category),
                    Money.Require(income.Money, income.Date), income.Date, NoteOf(income.Note))];

            case EditEntry edit:
                var editing = RequireLive(entry);

                var editBudget = BudgetAccess.Writable(BudgetAccess.To(budget, edit.UserId));

                if (editing.IsReturn)
                {
                    throw new DomainRejectedException("Edit the return instead.");
                }

                var name = RequireName(edit.Name);
                var category = CategoryName.Resolve(editBudget.CategoriesOf(editing.Kind), edit.Category);
                var money = Money.Require(edit.Money, edit.Date);
                var note = NoteOf(edit.Note);
                return editing.Name == name && editing.Category == category && editing.Money == money &&
                       editing.Date == edit.Date && editing.Note == note
                    ? []
                    : [new MoneyEntryEdited(editing.Id, editing.UserId, at, name, category, money, edit.Date, note)];

            case DeleteEntry delete:
                var deleting = entry ?? throw new DomainRejectedException("That entry does not exist.", Unrecoverable: true);
                BudgetAccess.Writable(BudgetAccess.To(budget, delete.UserId));
                return deleting.Deleted ? [] : [new MoneyEntryDeleted(deleting.Id, deleting.UserId, at)];

            default:
                throw new DomainRejectedException($"A money entry cannot handle {command.GetType().Name}.");
        }
    }

    public static void GuardPurchase(MoneyEntry purchase, EditEntry edit, ReturnState returns)
    {
        if (returns.Returns.Count == 0)
        {
            return;
        }

        if (edit.Money.Currency.Trim().ToUpperInvariant() != purchase.Money.Currency ||
            edit.Money.RateToPln != purchase.Money.RateToPln && purchase.Money.Currency != Currencies.Pln)
        {
            throw new DomainRejectedException("A purchase with returns keeps its currency and rate.");
        }

        if (edit.Money.Amount < returns.Returned)
        {
            throw new DomainRejectedException("The amount can't be less than what was returned.");
        }

        if (edit.Date > returns.Returns.Min(returned => returned.Date))
        {
            throw new DomainRejectedException("A purchase can't be dated after its returns.");
        }
    }

    public static IReadOnlyList<DomainEvent> DecideReturn(
        MoneyEntry? entry, MoneyEntry? purchase, Budget? budget, IReadOnlyList<MoneyEntry> entries, ICommand command,
        DateTimeOffset at)
    {
        switch (command)
        {
            case RecordReturn record:
            {
                var bought = RequireLive(purchase);
                var owner = BudgetAccess.Writable(BudgetAccess.To(budget, record.UserId));
                RequireNew(entry);
                RequirePurchase(bought);
                var money = ReturnMoney(bought, record.Amount, record.Date);
                RequireWithin(ReturnState.Of(bought, entries), money.Amount);
                return [new ReturnRecorded(record.EntryId, owner.UserId, at, owner.Id, bought.Id, bought.Name,
                    bought.Category, money, record.Date, NoteOf(record.Note))];
            }
            case EditReturn edit:
            {
                var editing = RequireLive(entry);
                var bought = editing.IsReturn ? RequireLive(purchase) : throw Missing();
                BudgetAccess.Writable(BudgetAccess.To(budget, edit.UserId));
                var money = ReturnMoney(bought, edit.Amount, edit.Date);
                RequireWithin(ReturnState.Of(bought, entries.Where(other => other.Id != editing.Id)), money.Amount);
                var note = NoteOf(edit.Note);
                return editing.Money == money && editing.Date == edit.Date && editing.Note == note
                    ? []
                    : [new ReturnEdited(editing.Id, editing.UserId, at, money, edit.Date, note)];
            }
            default:
                throw new DomainRejectedException($"A money entry cannot handle {command.GetType().Name} as a return.");
        }
    }

    protected override void When(DomainEvent @event)
    {
        switch (@event)
        {
            case ExpenseRecorded expense:
                Recorded(expense.AggregateId, expense.UserId, expense.At, CategoryKind.Expense, expense.BudgetId,
                    expense.Name, expense.Category, expense.Money, expense.Date, expense.Note);
                FixedCostId = expense.FixedCostId;
                break;
            case IncomeRecorded income:
                Recorded(income.AggregateId, income.UserId, income.At, CategoryKind.Income, income.BudgetId,
                    income.Name, income.Category, income.Money, income.Date, income.Note);
                FixedCostId = income.FixedCostId;
                break;
            case ReturnRecorded returned:
                Recorded(returned.AggregateId, returned.UserId, returned.At, CategoryKind.Expense, returned.BudgetId,
                    returned.Name, returned.Category, returned.Money, returned.Date, returned.Note);
                ReturnOf = returned.PurchaseId;
                break;
            case ReturnEdited returnEdited:
                Money = returnEdited.Money;
                Date = returnEdited.Date;
                Note = returnEdited.Note;
                break;
            case MoneyEntryEdited edited:
                Name = edited.Name;
                Category = edited.Category;
                Money = edited.Money;
                Date = edited.Date;
                Note = edited.Note;
                break;
            case MoneyEntryRelabelled relabelled:
                Name = relabelled.Name;
                Category = relabelled.Category;
                break;
            case MoneyEntryRecategorised recategorised:
                Category = recategorised.Category;
                break;
            case MoneyEntryDeleted:
                Deleted = true;
                break;
            case MoneyEntryMoved:
                Deleted = true;
                break;
            case MoneyEntryMovedIn movedIn:
                Recorded(movedIn.AggregateId, movedIn.UserId, movedIn.At, movedIn.Kind, movedIn.BudgetId,
                    movedIn.Name, movedIn.Category, movedIn.Money, movedIn.Date, movedIn.Note);
                break;
        }
    }

    void Recorded(Guid id, Guid userId, DateTimeOffset at, CategoryKind kind, Guid budgetId, string name,
        string category, Money money, DateOnly date, string? note)
    {
        Id = id;
        UserId = userId;
        RecordedAt = at;
        Kind = kind;
        BudgetId = budgetId;
        Name = name;
        Category = category;
        Money = money;
        Date = date;
        Note = note;
    }

    static void RequireNew(MoneyEntry? entry)
    {
        if (entry is not null)
        {
            throw new DomainRejectedException("That entry already exists.");
        }
    }

    static MoneyEntry RequireLive(MoneyEntry? entry) => entry is null || entry.Deleted ? throw Missing() : entry;

    static DomainRejectedException Missing() => new("That entry does not exist.", Unrecoverable: true);

    static void RequirePurchase(MoneyEntry purchase)
    {
        if (purchase.Kind != CategoryKind.Expense || purchase.IsReturn)
        {
            throw new DomainRejectedException("Only an expense can be returned.");
        }
    }

    static Money ReturnMoney(MoneyEntry purchase, decimal amount, DateOnly date)
    {
        var money = Money.Require(purchase.Money with { Amount = amount }, date);
        return date < purchase.Date
            ? throw new DomainRejectedException("A return can't be dated before its purchase.")
            : money;
    }

    static void RequireWithin(ReturnState state, decimal amount)
    {
        if (amount > state.Left)
        {
            throw new DomainRejectedException("That is more than is left to return.");
        }
    }

    internal static string RequireName(string name)
    {
        var trimmed = name.Trim();

        if (trimmed.Length == 0)
        {
            throw new DomainRejectedException("An entry needs a name.");
        }

        return trimmed.Length > MaxNameLength
            ? throw new DomainRejectedException($"An entry name is at most {MaxNameLength} characters.")
            : trimmed;
    }

    internal static string? NoteOf(string? note)
    {
        if (string.IsNullOrWhiteSpace(note))
        {
            return null;
        }

        var trimmed = note.Trim();
        return trimmed.Length > MaxNoteLength
            ? throw new DomainRejectedException($"A note is at most {MaxNoteLength} characters.")
            : trimmed;
    }
}
