using PSPad.Abstractions;
using PSPad.Module.Money.Budgets;

namespace PSPad.App.State.Search;

public sealed class BudgetSearchSource(IDocumentStore<Budget> budgets) : ISearchSource
{
    public async Task<IReadOnlyList<SearchEntry>> LoadAsync(SearchScope scope, CancellationToken ct) =>
    [
        .. (await budgets.LoadAllAsync(scope.UserId, ct))
            .Where(budget => !budget.Deleted && budget.Admits(scope.UserId))
            .Select(budget => new SearchEntry(
                $"budget-{budget.Id}", SearchHitKind.Budget, budget.Name, "", BudgetLinks.For(budget.Id),
                finish: budget.IsArchived ? SearchFinish.Archived : SearchFinish.None,
                recency: budget.CreatedAt.UtcTicks))
    ];
}
