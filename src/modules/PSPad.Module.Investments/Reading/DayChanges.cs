namespace PSPad.Module.Investments.Reading;

public static class DayChanges
{
    public static DayChange OfAccount(
        AccountFigures figures, IReadOnlyDictionary<string, PriceHistory> pricesByTicker, FxBook fx, DateOnly today,
        IReadOnlySet<string> quotedToday)
    {
        var open = figures.Positions.Where(position => position.Quantity > 0).ToList();
        var counted = open
            .Select(position => Moved(position, pricesByTicker.GetValueOrDefault(position.Ticker), figures.Currency, fx, today,
                quotedToday.Contains(position.Ticker)))
            .OfType<(decimal Change, decimal Previous)>()
            .ToList();

        return new DayChange(
            Valuation.Money(counted.Sum(entry => entry.Change)),
            Valuation.Money(counted.Sum(entry => entry.Previous)),
            counted.Count,
            open.Count,
            counted.Any(entry => entry.Change != 0));
    }

    public static DayChange InPln(IEnumerable<(AccountFigures Figures, DayChange Change)> accounts, FxBook fx, DateOnly today)
    {
        var all = accounts.ToList();
        var priced = all
            .Select(entry => (entry.Change, Rate: fx.ToPln(entry.Figures.Currency, today)))
            .Where(entry => entry.Rate is not null)
            .ToList();

        return new DayChange(
            priced.Sum(entry => Valuation.Money(entry.Change.Change * entry.Rate!.Value)),
            priced.Sum(entry => Valuation.Money(entry.Change.Previous * entry.Rate!.Value)),
            priced.Sum(entry => entry.Change.Counted),
            all.Sum(entry => entry.Change.Open),
            priced.Any(entry => entry.Change.Moved));
    }

    static (decimal Change, decimal Previous)? Moved(
        Position position, PriceHistory? prices, string currency, FxBook fx, DateOnly today, bool quotedToday)
    {
        if (prices?.On(today) is not { } last)
        {
            return null;
        }

        if (last.Date < today)
        {
            return quotedToday && InAccount(prices, last.Close * position.Quantity, currency, fx, last.Date) is { } now
                ? (0m, now)
                : null;
        }

        return prices.On(today.AddDays(-1)) is { } before
               && InAccount(prices, (last.Close - before.Close) * position.Quantity, currency, fx, last.Date) is { } change
               && InAccount(prices, before.Close * position.Quantity, currency, fx, last.Date) is { } previous
            ? (change, previous)
            : null;
    }

    static decimal? InAccount(PriceHistory prices, decimal amount, string currency, FxBook fx, DateOnly day) =>
        fx.Convert(amount * prices.UnitFactor, prices.MajorCurrency, currency, day);
}
