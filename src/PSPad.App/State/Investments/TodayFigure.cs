using Microsoft.Extensions.Localization;
using PSPad.App.Resources;

namespace PSPad.App.State.Investments;

public sealed record TodayFigure(decimal Change, string Value, string Meta)
{
    public static TodayFigure? For(InvestmentOverview overview, Guid? accountId, IStringLocalizer<InvestmentsStrings> text)
    {
        if (overview.DayChangeOf(accountId) is not { Shown: true } change)
        {
            return null;
        }

        var currency = accountId is { } id ? overview.Account(id)?.Currency ?? "PLN" : "PLN";
        var share = InvestmentText.Percent(change.Share);
        var meta = change.Counted < change.Open
            ? $"{share} · {text["TodayCovers", change.Counted, change.Open].Value}"
            : share;
        return new TodayFigure(change.Change, InvestmentText.Signed(change.Change, currency), meta);
    }
}
