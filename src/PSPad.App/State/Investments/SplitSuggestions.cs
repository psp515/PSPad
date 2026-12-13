using PSPad.Module.Investments.Instruments;
using PSPad.Module.Investments.Operations;

namespace PSPad.App.State.Investments;

public static class SplitSuggestions
{
    public static IReadOnlyList<StockSplit> For(
        Instrument? instrument, IReadOnlyList<StockSplit> quoteSplits,
        IEnumerable<InvestmentOperation> operations, string ticker, TimeZoneInfo zone)
    {
        var live = operations.Where(operation => !operation.Deleted && operation.Ticker == ticker).ToList();
        if (live.Count == 0)
        {
            return [];
        }

        var firstDay = live.Min(operation => DayOf(operation, zone));
        var adjustableDays = live
            .Where(operation => operation.Kind is OperationKind.Buy or OperationKind.Sell or OperationKind.SharesReceived)
            .Select(operation => DayOf(operation, zone))
            .ToList();
        var recorded = instrument?.Splits ?? [];
        var dismissed = instrument?.DismissedSplits ?? [];
        return
        [
            .. quoteSplits.Where(split =>
                split.On > firstDay
                && adjustableDays.Any(day => day < split.On)
                && recorded.All(existing => existing.On != split.On)
                && !dismissed.Contains(split))
        ];
    }

    static DateOnly DayOf(InvestmentOperation operation, TimeZoneInfo zone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(operation.At, zone).DateTime);
}
