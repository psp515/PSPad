using System.Text.Json.Serialization;
using PSPad.Abstractions;
using PSPad.Module.Money.Budgets;
using PSPad.Module.Money.Entries;
using PSPad.Module.Money.Values;

namespace PSPad.Module.Money.FixedCosts;

public sealed class FixedCost : Aggregate
{
    public const int MaxNameLength = ContentLimits.Name;

    static readonly byte[] Salt = Guid.Parse("66697865-6463-6f73-7473-000000000001").ToByteArray();

    [JsonInclude]
    public Guid BudgetId { get; private set; }

    [JsonInclude]
    public Guid TaskId { get; private set; }

    [JsonInclude]
    public CategoryKind Kind { get; private set; }

    [JsonInclude]
    public string Name { get; private set; } = "";

    [JsonInclude]
    public string Category { get; private set; } = "";

    [JsonInclude]
    public decimal Amount { get; private set; }

    [JsonInclude]
    public DateTimeOffset LinkedAt { get; private set; }

    public static Guid IdFor(Guid taskId)
    {
        var bytes = taskId.ToByteArray();
        for (var index = 0; index < bytes.Length; index++)
        {
            bytes[index] ^= Salt[index];
        }

        return new Guid(bytes);
    }

    public static Guid EntryIdFor(Guid fixedCostId, DateOnly? occurrence)
    {
        var bytes = fixedCostId.ToByteArray();
        var day = BitConverter.GetBytes(occurrence?.DayNumber ?? 0);
        for (var index = 0; index < day.Length; index++)
        {
            bytes[index] ^= day[index];
        }

        bytes[15] ^= 0x5A;
        return new Guid(bytes);
    }

    public static IReadOnlyList<(Aggregate Aggregate, IReadOnlyList<DomainEvent> Events)> Accrue(
        FixedCost? cost, Budget? budget, MoneyEntry? existing, AccrueFixedCost command, DateTimeOffset at)
    {
        if (existing is not null)
        {
            return [];
        }

        var live = RequireLive(cost);
        var owner = BudgetAccess.Writable(budget ?? throw new DomainRejectedException("That budget does not exist.",
            Unrecoverable: true));
        var money = new Money(live.Amount, Currencies.Pln, 1m, command.Day);
        var entryId = EntryIdFor(live.Id, command.Occurrence);
        DomainEvent recorded = live.Kind == CategoryKind.Income
            ? new IncomeRecorded(entryId, owner.UserId, at, owner.Id, live.Name, live.Category, money, command.Day, null)
                { FixedCostId = live.Id }
            : new ExpenseRecorded(entryId, owner.UserId, at, owner.Id, live.Name, live.Category, money, command.Day, null)
                { FixedCostId = live.Id };

        var entry = new MoneyEntry();
        entry.ApplyAll([recorded]);

        var categoryEvents = Budget.Decide(owner,
            new AddCategory(command.CommandId, owner.UserId, owner.Id, live.Kind, live.Category), at);
        owner.ApplyAll(categoryEvents);

        return categoryEvents.Count == 0
            ? [(entry, [recorded])]
            : [(owner, categoryEvents), (entry, [recorded])];
    }

    public bool Uses(CategoryKind kind, string category) =>
        !Deleted && Kind == kind && string.Equals(Category, category.Trim(), StringComparison.OrdinalIgnoreCase);

    public static IReadOnlyList<DomainEvent> Relabel(FixedCost cost, string category, DateTimeOffset at) =>
        cost.Category == category ? [] : [new FixedCostRecategorised(cost.Id, cost.UserId, at, category)];

    public static IReadOnlyList<DomainEvent> Decide(FixedCost? cost, Budget? budget, ICommand command, DateTimeOffset at)
    {
        switch (command)
        {
            case CreateFixedCost create:
                var owner = BudgetAccess.Writable(BudgetAccess.To(budget, create.UserId));
                if (cost is { Deleted: false })
                {
                    throw new DomainRejectedException("That task already pays a fixed cost.", Unrecoverable: true);
                }

                return [new FixedCostCreated(IdFor(create.TaskId), owner.UserId, at, owner.Id, create.TaskId, create.Kind,
                    RequireName(create.Name), CategoryName.Resolve(owner.CategoriesOf(create.Kind), create.Category),
                    RequireAmount(create.Amount))];

            case EditFixedCost edit:
                var editing = RequireLive(cost);
                var editBudget = BudgetAccess.Writable(BudgetAccess.To(budget, edit.UserId));
                var name = RequireName(edit.Name);
                var category = CategoryName.Resolve(editBudget.CategoriesOf(edit.Kind), edit.Category);
                var amount = RequireAmount(edit.Amount);
                return editing.Kind == edit.Kind && editing.Name == name && editing.Category == category &&
                       editing.Amount == amount
                    ? []
                    : [new FixedCostEdited(editing.Id, editing.UserId, at, edit.Kind, name, category, amount)];

            case DeleteFixedCost delete:
                var deleting = cost ?? throw Missing();
                BudgetAccess.Writable(BudgetAccess.To(budget, delete.UserId));
                return deleting.Deleted ? [] : [new FixedCostDeleted(deleting.Id, deleting.UserId, at)];

            default:
                throw new DomainRejectedException($"A fixed cost cannot handle {command.GetType().Name}.");
        }
    }

    protected override void When(DomainEvent @event)
    {
        switch (@event)
        {
            case FixedCostCreated created:
                Id = created.AggregateId;
                UserId = created.UserId;
                BudgetId = created.BudgetId;
                TaskId = created.TaskId;
                Kind = created.Kind;
                Name = created.Name;
                Category = created.Category;
                Amount = created.Amount;
                LinkedAt = created.At;
                Deleted = false;
                break;
            case FixedCostEdited edited:
                Kind = edited.Kind;
                Name = edited.Name;
                Category = edited.Category;
                Amount = edited.Amount;
                break;
            case FixedCostRecategorised recategorised:
                Category = recategorised.Category;
                break;
            case FixedCostDeleted:
                Deleted = true;
                break;
        }
    }

    internal static FixedCost RequireLive(FixedCost? cost) => cost is null || cost.Deleted ? throw Missing() : cost;

    internal static DomainRejectedException Missing() => new("That fixed cost no longer exists.", Unrecoverable: true);

    static string RequireName(string name)
    {
        var trimmed = name.Trim();

        if (trimmed.Length == 0)
        {
            throw new DomainRejectedException("A fixed cost needs a name.");
        }

        return trimmed.Length > MaxNameLength
            ? throw new DomainRejectedException($"A fixed cost name is at most {MaxNameLength} characters.")
            : trimmed;
    }

    static decimal RequireAmount(decimal amount)
    {
        if (amount <= 0)
        {
            throw new DomainRejectedException("A fixed cost needs an amount above zero.");
        }

        return decimal.Round(amount, 2) == amount
            ? amount
            : throw new DomainRejectedException("An amount has at most 2 decimal places.");
    }
}
