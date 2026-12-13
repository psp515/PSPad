using PSPad.Module.Investments.Instruments;
using PSPad.Module.Investments.Operations;
using PSPad.Module.Investments.Reading;

namespace PSPad.App.State.Investments;

public sealed record SplitPreview(decimal Quantity, decimal Price, decimal NewQuantity, decimal NewPrice)
{
    public static SplitPreview? For(
        IEnumerable<InvestmentOperation> operations, string ticker, DateOnly on, int numerator, int denominator, TimeZoneInfo zone)
    {
        if (numerator is < 1 or > StockSplit.MaxRatio || denominator is < 1 or > StockSplit.MaxRatio)
        {
            return null;
        }

        var first = operations
            .Where(operation => !operation.Deleted && operation.Ticker == ticker
                && operation.Kind is OperationKind.Buy or OperationKind.SharesReceived
                && operation.Quantity is not null && operation.Price is not null
                && LiveOperations.DayOf(operation, zone) < on)
            .MinBy(operation => operation.At);
        return first is { Quantity: { } quantity, Price: { } price }
            ? new SplitPreview(quantity, price, quantity * numerator / denominator, price * denominator / numerator)
            : null;
    }
}
