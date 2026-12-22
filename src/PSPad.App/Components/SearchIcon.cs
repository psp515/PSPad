using MudBlazor;
using PSPad.App.State.Search;

namespace PSPad.App.Components;

public static class SearchIcon
{
    public static string For(SearchHit hit) => hit.Kind switch
    {
        SearchHitKind.Area => Icons.Material.Outlined.Folder,
        SearchHitKind.List when hit.ListKind is { } kind => ListIcon.For(kind),
        SearchHitKind.List => Icons.Material.Outlined.Checklist,
        SearchHitKind.Task when hit.Finish != SearchFinish.None => Icons.Material.Outlined.CheckCircle,
        SearchHitKind.Task => Icons.Material.Outlined.RadioButtonUnchecked,
        SearchHitKind.Goal => Icons.Material.Outlined.Flag,
        SearchHitKind.Budget => Icons.Material.Outlined.AccountBalanceWallet,
        SearchHitKind.InvestmentAccount => Icons.Material.Outlined.ShowChart,
        SearchHitKind.Instrument => Icons.Material.Outlined.CandlestickChart,
        SearchHitKind.ReferenceItem => Icons.Material.Outlined.LibraryBooks,
        SearchHitKind.InboxItem => Icons.Material.Outlined.Inbox,
        SearchHitKind.Habit => Icons.Material.Outlined.EventRepeat,
        _ => Icons.Material.Outlined.ReceiptLong
    };
}
