using System.Globalization;
using PSPad.Abstractions;
using PSPad.Module.Money.Budgets;
using PSPad.Module.Money.Entries;

namespace PSPad.App.State.Search;

public sealed class EntrySearchSource(IDocumentStore<Budget> budgets, IDocumentStore<MoneyEntry> entries) : ISearchSource
{
    const string EntriesTab = "entries";
    const string Separator = " · ";

    public async Task<IReadOnlyList<SearchEntry>> LoadAsync(SearchScope scope, CancellationToken ct)
    {
        var live = (await budgets.LoadAllAsync(scope.UserId, ct))
            .Where(budget => !budget.Deleted && budget.Admits(scope.UserId))
            .ToDictionary(budget => budget.Id);

        var found = new List<SearchEntry>();

        foreach (var entry in await entries.LoadAllAsync(scope.UserId, ct))
        {
            if (!entry.Deleted && live.TryGetValue(entry.BudgetId, out var budget))
            {
                found.Add(new SearchEntry(
                    $"entry-{entry.Id}", SearchHitKind.Entry, entry.Name, PathOf(budget, entry), HrefOf(entry),
                    [entry.Category], entry.Note ?? "",
                    budget.IsArchived ? SearchFinish.Archived : SearchFinish.None,
                    entry.Date.DayNumber));
            }
        }

        return found;
    }

    static string PathOf(Budget budget, MoneyEntry entry) => string.Join(
        Separator,
        budget.Name,
        entry.Date.ToString("d", CultureInfo.CurrentCulture),
        MoneyText.Signed(entry.Kind, entry.Money.Amount, entry.Money.Currency));

    static string HrefOf(MoneyEntry entry)
    {
        var tab = BudgetLinks.ForTab(entry.BudgetId, EntriesTab);
        return entry.ReturnOf is null ? EntryQuery.For(tab, entry.Id) : EntryQuery.ForReturn(tab, entry.Id);
    }
}
