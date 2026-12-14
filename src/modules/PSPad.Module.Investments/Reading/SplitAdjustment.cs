using System.Numerics;
using PSPad.Module.Investments.Instruments;
using PSPad.Module.Investments.Operations;

namespace PSPad.Module.Investments.Reading;

public static class SplitAdjustment
{
    public static IReadOnlyList<InvestmentOperation> Apply(
        IEnumerable<InvestmentOperation> operations, IEnumerable<Instrument> instruments, TimeZoneInfo zone)
    {
        var splitsByTicker = instruments.GroupBy(instrument => instrument.Ticker, StringComparer.Ordinal)
            .Select(group => group.First())
            .Where(instrument => instrument.Splits.Count > 0)
            .ToDictionary(instrument => instrument.Ticker, instrument => instrument.Splits, StringComparer.Ordinal);
        return splitsByTicker.Count == 0
            ? [.. operations]
            : [.. operations.Select(operation => Adjusted(operation, splitsByTicker, zone))];
    }

    static InvestmentOperation Adjusted(
        InvestmentOperation operation, IReadOnlyDictionary<string, IReadOnlyList<StockSplit>> splitsByTicker, TimeZoneInfo zone)
    {
        if (operation.Deleted
            || operation.Kind is not (OperationKind.Buy or OperationKind.Sell or OperationKind.SharesReceived)
            || operation.Ticker is not { } ticker
            || !splitsByTicker.TryGetValue(ticker, out var splits))
        {
            return operation;
        }

        var day = LiveOperations.DayOf(operation, zone);
        var later = splits.Where(split => split.On > day).ToList();
        if (later.Count == 0)
        {
            return operation;
        }

        BigInteger numerator = 1;
        BigInteger denominator = 1;
        foreach (var split in later)
        {
            numerator *= split.Numerator;
            denominator *= split.Denominator;
            var common = BigInteger.GreatestCommonDivisor(numerator, denominator);
            numerator /= common;
            denominator /= common;
        }

        return numerator == denominator ? operation : operation.SplitBy((decimal)numerator, (decimal)denominator);
    }
}
