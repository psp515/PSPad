using PSPad.Abstractions;
using PSPad.Module.Money.Budgets;

namespace PSPad.Module.Money.Entries;

public static class MoneyEntryMove
{
    public static IReadOnlyList<(Aggregate Aggregate, IReadOnlyList<DomainEvent> Events)> Write(
        MoneyEntry? entry, Budget? from, Budget? to, IReadOnlyList<MoneyEntry> fromEntries, MoneyEntry? existing,
        MoveEntry move, DateTimeOffset at)
    {
        var moving = entry is null || entry.Deleted
            ? throw new DomainRejectedException("That entry does not exist.", Unrecoverable: true)
            : entry;
        var source = BudgetAccess.Writable(BudgetAccess.To(from, move.UserId));
        var target = BudgetAccess.Writable(BudgetAccess.To(to, move.UserId));

        if (source.Id == target.Id)
        {
            return [(moving, [])];
        }

        Guard(moving, fromEntries);

        if (existing is not null)
        {
            throw new DomainRejectedException("That entry already exists.");
        }

        var category = CategoryName.Resolve(target.CategoriesOf(moving.Kind), moving.Category);
        var categoryEvents = Budget.Decide(target,
            new AddCategory(move.CommandId, move.UserId, target.Id, moving.Kind, category), at);
        target.ApplyAll(categoryEvents);

        IReadOnlyList<DomainEvent> outEvents = [new MoneyEntryMoved(moving.Id, moving.UserId, at, target.Id, move.NewEntryId)];
        moving.ApplyAll(outEvents);

        IReadOnlyList<DomainEvent> inEvents =
        [
            new MoneyEntryMovedIn(move.NewEntryId, target.UserId, at, target.Id, moving.Kind, moving.Name, category,
                moving.Money, moving.Date, moving.Note, moving.Id)
        ];
        var copy = new MoneyEntry();
        copy.ApplyAll(inEvents);

        return categoryEvents.Count == 0
            ? [(moving, outEvents), (copy, inEvents)]
            : [(target, categoryEvents), (moving, outEvents), (copy, inEvents)];
    }

    static void Guard(MoneyEntry entry, IReadOnlyList<MoneyEntry> fromEntries)
    {
        if (entry.IsReturn)
        {
            throw new DomainRejectedException("A return can't move to another budget.");
        }

        if (entry.FixedCostId is not null)
        {
            throw new DomainRejectedException("An entry from a fixed cost can't move to another budget.");
        }

        if (entry.Kind == CategoryKind.Expense && ReturnState.Of(entry, fromEntries).Returns.Count > 0)
        {
            throw new DomainRejectedException("A purchase with returns can't move to another budget.");
        }
    }
}
