namespace PSPad.App.State.Investments;

public static class PortfolioAllocation
{
    public const int MaxSlices = 6;

    public static IReadOnlyList<AllocationSlice> For(IEnumerable<(string Ticker, decimal Value)> holdings)
    {
        var merged = holdings
            .GroupBy(holding => holding.Ticker)
            .Select(group => (Ticker: group.Key, Value: group.Sum(holding => holding.Value)))
            .Where(holding => holding.Value > 0)
            .OrderByDescending(holding => holding.Value)
            .ThenBy(holding => holding.Ticker, StringComparer.Ordinal)
            .ToList();
        var total = merged.Sum(holding => holding.Value);
        if (total <= 0)
        {
            return [];
        }

        var kept = merged.Count > MaxSlices ? merged.Take(MaxSlices - 1).ToList() : merged;
        List<(string? Ticker, decimal Value)> slices = [.. kept.Select(holding => ((string?)holding.Ticker, holding.Value))];
        if (kept.Count < merged.Count)
        {
            slices.Add((null, merged.Skip(kept.Count).Sum(holding => holding.Value)));
        }

        return [.. slices.Select(slice => new AllocationSlice(slice.Ticker, slice.Value, slice.Value / total))];
    }

    public static IReadOnlyList<AllocationSlice> Of(InvestmentOverview overview, Guid? accountId)
    {
        var accounts = accountId is { } id ? overview.Accounts.Where(account => account.Id == id) : overview.Open;
        return For(accounts
            .Where(account => overview.Figures.ContainsKey(account.Id))
            .Select(account => (account, rate: accountId is null ? overview.Fx.ToPln(account.Currency, overview.Today) : 1m))
            .Where(entry => entry.rate is not null)
            .SelectMany(entry => overview.Figures[entry.account.Id].Positions
                .Where(position => position.Quantity > 0)
                .Select(position => (position.Ticker, position.Value * entry.rate!.Value))));
    }
}
