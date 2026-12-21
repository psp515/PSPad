using System.Globalization;
using Microsoft.Extensions.Localization;
using PSPad.App.Resources;
using PSPad.App.State.Investments;
using PSPad.Module.Investments.Reading;
using PSPad.Module.Money.Values;

namespace PSPad.App.Components.Investments;

public static class InvestmentBreakdown
{
    public static IReadOnlyList<BreakdownRow> For(
        AccountFigures figures, IStringLocalizer<InvestmentsStrings> text, SecondaryFigures? secondary = null)
    {
        var currency = figures.Currency;
        var rows = new List<BreakdownRow>(Results(currency, figures.RealizedGains, figures.RealizedLosses, figures.Unrealized,
            figures.DividendsNet, figures.PassiveIncome, figures.Fees, text, secondary))
        {
            Plain("put-in", text["PutIn"], figures.PutIn, currency, MoneySecondary(secondary, pln => pln.PutInPln)),
            Plain("taken-out", text["TakenOut"], figures.TakenOut, currency, MoneySecondary(secondary, pln => pln.TakenOutPln)),
        };
        if (figures.MovedIn != 0)
        {
            rows.Add(Plain("moved-in", text["MovedIn"], figures.MovedIn, currency, MoneySecondary(secondary, pln => pln.MovedInPln)));
        }

        if (figures.MovedOut != 0)
        {
            rows.Add(Plain("moved-out", text["MovedOut"], figures.MovedOut, currency, MoneySecondary(secondary, pln => pln.MovedOutPln)));
        }

        if (figures.AverageRate is { } rate)
        {
            rows.Add(new BreakdownRow("average-rate", text["AverageRate"],
                text["AverageRateValue", currency, rate.ToString("N4", CultureInfo.CurrentCulture)], 0m, false, false));
        }

        if (figures.PlnSpent is { } spent)
        {
            rows.Add(new BreakdownRow("pln-spent", text["PlnSpent", currency], InvestmentText.Money(spent, Currencies.Pln), spent, false, false));
        }

        return rows;
    }

    public static IReadOnlyList<BreakdownRow> For(
        PortfolioFigures figures, IStringLocalizer<InvestmentsStrings> text, SecondaryFigures? secondary = null) =>
    [
        .. Results(Currencies.Pln, figures.RealizedGainsPln, figures.RealizedLossesPln, figures.UnrealizedPln,
            figures.DividendsNetPln, figures.PassiveIncomePln, figures.FeesPln, text, secondary),
        Signed("currency", text["CurrencyDifference"], figures.CurrencyDifferencePln, Currencies.Pln, false,
            SignedSecondary(secondary, pln => pln.CurrencyDifferencePln)),
        Plain("put-in", text["PutIn"], figures.PutInPln, Currencies.Pln, MoneySecondary(secondary, pln => pln.PutInPln)),
        Plain("taken-out", text["TakenOut"], figures.TakenOutPln, Currencies.Pln, MoneySecondary(secondary, pln => pln.TakenOutPln)),
    ];

    static IEnumerable<BreakdownRow> Results(
        string currency, decimal gains, decimal losses, decimal unrealized, decimal dividendsNet, decimal passive, decimal fees,
        IStringLocalizer<InvestmentsStrings> text, SecondaryFigures? secondary) =>
    [
        Signed("unrealized", text["Unrealized"], unrealized, currency, true, SignedSecondary(secondary, pln => pln.UnrealizedPln)),
        Signed("realized", text["RealizedResult"], gains + losses, currency, true,
            SignedSecondary(secondary, pln => pln.RealizedResultPln),
            text["RealizedSplit", InvestmentText.Signed(gains), InvestmentText.Signed(losses)]),
        Signed("dividends", text["DividendsNet"], dividendsNet, currency, true, SignedSecondary(secondary, pln => pln.DividendsNetPln)),
        Signed("fees", text["Fees"], -fees, currency, true, SignedSecondary(secondary, pln => -pln.FeesPln)),
        Signed("passive", text["PassiveIncome"], passive, currency, false, SignedSecondary(secondary, pln => pln.PassiveIncomePln)),
    ];

    static string? SignedSecondary(SecondaryFigures? secondary, Func<PortfolioFigures, decimal> pick) =>
        secondary is null ? null : secondary.Signed(pick(secondary.Pln));

    static string? MoneySecondary(SecondaryFigures? secondary, Func<PortfolioFigures, decimal> pick) =>
        secondary is null ? null : secondary.Money(pick(secondary.Pln));

    static BreakdownRow Plain(string key, string label, decimal amount, string currency, string? secondary) =>
        new(key, label, InvestmentText.Money(amount, currency), amount, false, false, secondary);

    static BreakdownRow Signed(string key, string label, decimal amount, string currency, bool lead, string? secondary, string? meta = null) =>
        new(key, label, InvestmentText.Signed(amount, currency), amount, true, lead, secondary, meta);
}
