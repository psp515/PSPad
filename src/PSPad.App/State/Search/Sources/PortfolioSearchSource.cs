using PSPad.Abstractions;
using PSPad.App.State.Investments;
using PSPad.Module.Investments.Accounts;
using PSPad.Module.Investments.Instruments;
using PSPad.Module.Investments.Operations;

namespace PSPad.App.State.Search;

public sealed class PortfolioSearchSource(
    IDocumentStore<InvestmentAccount> accounts,
    IDocumentStore<InvestmentOperation> operations,
    IDocumentStore<Instrument> instruments) : ISearchSource
{
    const string Separator = " · ";
    const string Xtb = "XTB";

    public async Task<IReadOnlyList<SearchEntry>> LoadAsync(SearchScope scope, CancellationToken ct)
    {
        var live = (await accounts.LoadAllAsync(scope.UserId, ct))
            .Where(account => !account.Deleted && account.UserId == scope.UserId)
            .ToDictionary(account => account.Id);

        var names = (await instruments.LoadAllAsync(scope.UserId, ct))
            .Where(instrument => !instrument.Deleted && instrument.UserId == scope.UserId)
            .GroupBy(instrument => instrument.Ticker)
            .ToDictionary(group => group.Key, group => group.First().Name);

        var held = (await operations.LoadAllAsync(scope.UserId, ct))
            .Where(operation => !operation.Deleted && operation.Ticker is { Length: > 0 } && live.ContainsKey(operation.AccountId))
            .Select(operation => (Ticker: operation.Ticker!, operation.AccountId))
            .Distinct();

        return
        [
            .. live.Values.Select(account => new SearchEntry(
                $"account-{account.Id}", SearchHitKind.InvestmentAccount, account.Name, PathOf(account),
                InvestmentLinks.For(account.Id), [account.BrokerAccountNumber ?? ""],
                finish: FinishOf(account), recency: account.CreatedAt.UtcTicks)),
            .. held.Select(holding => new SearchEntry(
                $"instrument-{holding.AccountId}-{holding.Ticker}", SearchHitKind.Instrument, holding.Ticker,
                live[holding.AccountId].Name, InvestmentLinks.For(holding.AccountId),
                [names.GetValueOrDefault(holding.Ticker, "")],
                finish: FinishOf(live[holding.AccountId])))
        ];
    }

    static string PathOf(InvestmentAccount account) =>
        account.Broker == Broker.Xtb ? $"{Xtb}{Separator}{account.Currency}" : account.Currency;

    static SearchFinish FinishOf(InvestmentAccount account) =>
        account.IsArchived ? SearchFinish.Archived : SearchFinish.None;
}
