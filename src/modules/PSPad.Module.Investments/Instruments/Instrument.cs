using System.Text.Json.Serialization;
using PSPad.Abstractions;

namespace PSPad.Module.Investments.Instruments;

public sealed class Instrument : Aggregate
{
    public const int MaxTickerLength = 24;

    public const int MaxQuoteSymbolLength = 24;

    public const int MaxNameLength = 64;

    public const int MaxSplits = 50;

    static readonly byte[] Salt = Guid.Parse("696e7374-7275-6d65-6e74-000000000001").ToByteArray();

    [JsonInclude]
    public string Ticker { get; private set; } = "";

    [JsonInclude]
    public string Name { get; private set; } = "";

    [JsonInclude]
    public string QuoteSymbol { get; private set; } = "";

    [JsonInclude]
    public DateTimeOffset UpdatedAt { get; private set; }

    [JsonInclude]
    List<StockSplit> _splits = [];

    [JsonInclude]
    List<StockSplit> _dismissedSplits = [];

    public IReadOnlyList<StockSplit> Splits => _splits;

    public IReadOnlyList<StockSplit> DismissedSplits => _dismissedSplits;

    public static Guid IdFor(Guid userId, string ticker) =>
        DeterministicId.From(userId, Salt, DeterministicId.Fnv1a64(ticker.Trim().ToUpperInvariant()));

    public static IReadOnlyList<DomainEvent> Decide(Instrument? instrument, ICommand command, DateTimeOffset at)
    {
        switch (command)
        {
            case EnsureInstrument ensure:
                var ticker = RequireTicker(ensure.Ticker);
                if (instrument is not null)
                {
                    return [];
                }

                return [new InstrumentEnsured(IdFor(ensure.UserId, ticker), ensure.UserId, at, ticker,
                    NameOf(ensure.Name, ticker), QuoteSymbols.DefaultFor(ticker))];

            case SetQuoteSymbol set:
                var setting = instrument is null || instrument.UserId != set.UserId
                    ? throw new DomainRejectedException("That instrument does not exist.", Unrecoverable: true)
                    : instrument;
                var symbol = RequireSymbol(set.Symbol);
                return setting.QuoteSymbol == symbol ? [] : [new QuoteSymbolSet(setting.Id, setting.UserId, at, symbol)];

            case RecordSplit record:
                var recording = Owned(instrument, record.UserId);
                var split = RequireSplit(record.On, record.Numerator, record.Denominator);
                if (split.On > DateOnly.FromDateTime(at.UtcDateTime).AddDays(1))
                {
                    throw new DomainRejectedException("A split can't be in the future.");
                }

                var sameDay = recording._splits.FirstOrDefault(existing => existing.On == split.On);
                if (sameDay is not null)
                {
                    return sameDay == split
                        ? []
                        : throw new DomainRejectedException("That ticker already has a split on that day.");
                }

                return recording._splits.Count >= MaxSplits
                    ? throw new DomainRejectedException($"A ticker has at most {MaxSplits} splits.")
                    : [new SplitRecorded(recording.Id, recording.UserId, at, split)];

            case RemoveSplit remove:
                var removing = Owned(instrument, remove.UserId);
                return removing._splits.Any(existing => existing.On == remove.On)
                    ? [new SplitRemoved(removing.Id, removing.UserId, at, remove.On)]
                    : [];

            case DismissSplit dismiss:
                var dismissing = Owned(instrument, dismiss.UserId);
                var dismissed = RequireSplit(dismiss.On, dismiss.Numerator, dismiss.Denominator);
                if (dismissing._dismissedSplits.Contains(dismissed))
                {
                    return [];
                }

                return dismissing._dismissedSplits.Count >= MaxSplits
                    ? throw new DomainRejectedException($"A ticker has at most {MaxSplits} dismissed splits.")
                    : [new SplitDismissed(dismissing.Id, dismissing.UserId, at, dismissed)];

            default:
                throw new DomainRejectedException($"An instrument cannot handle {command.GetType().Name}.");
        }
    }

    protected override void When(DomainEvent @event)
    {
        UpdatedAt = @event.At;

        switch (@event)
        {
            case InstrumentEnsured ensured:
                Id = ensured.AggregateId;
                UserId = ensured.UserId;
                Ticker = ensured.Ticker;
                Name = ensured.Name;
                QuoteSymbol = ensured.QuoteSymbol;
                break;
            case QuoteSymbolSet set:
                QuoteSymbol = set.Symbol;
                break;
            case SplitRecorded recorded:
                _splits.Add(recorded.Split);
                _splits.Sort((left, right) => left.On.CompareTo(right.On));
                break;
            case SplitRemoved removed:
                _splits.RemoveAll(existing => existing.On == removed.On);
                break;
            case SplitDismissed dismissed:
                _dismissedSplits.Add(dismissed.Split);
                break;
        }
    }

    static Instrument Owned(Instrument? instrument, Guid userId) =>
        instrument is null || instrument.UserId != userId
            ? throw new DomainRejectedException("That instrument does not exist.", Unrecoverable: true)
            : instrument;

    static StockSplit RequireSplit(DateOnly on, int numerator, int denominator) =>
        numerator is < 1 or > StockSplit.MaxRatio || denominator is < 1 or > StockSplit.MaxRatio || numerator == denominator
            ? throw new DomainRejectedException(
                $"A split is between 1 and {StockSplit.MaxRatio} new shares for 1 to {StockSplit.MaxRatio} old ones, and changes the count.")
            : new StockSplit(on, numerator, denominator);

    internal static string RequireTicker(string ticker)
    {
        var normalised = ticker.Trim().ToUpperInvariant();

        if (normalised.Length == 0)
        {
            throw new DomainRejectedException("An instrument needs a ticker.");
        }

        return normalised.Length > MaxTickerLength
            ? throw new DomainRejectedException($"A ticker is at most {MaxTickerLength} characters.")
            : normalised;
    }

    static string RequireSymbol(string symbol)
    {
        var normalised = symbol.Trim().ToUpperInvariant();

        if (normalised.Length == 0)
        {
            throw new DomainRejectedException("An instrument needs a quote symbol.");
        }

        return normalised.Length > MaxQuoteSymbolLength
            ? throw new DomainRejectedException($"A quote symbol is at most {MaxQuoteSymbolLength} characters.")
            : normalised;
    }

    static string NameOf(string name, string ticker)
    {
        var trimmed = name.Trim();

        if (trimmed.Length == 0)
        {
            return ticker;
        }

        return trimmed.Length > MaxNameLength
            ? throw new DomainRejectedException($"An instrument name is at most {MaxNameLength} characters.")
            : trimmed;
    }
}
