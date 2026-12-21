namespace PSPad.App.State.Search;

public static class SearchGroups
{
    public const int Preview = 5;

    public static SearchGroupKind Of(SearchHitKind kind) => kind switch
    {
        SearchHitKind.Area => SearchGroupKind.Areas,
        SearchHitKind.List => SearchGroupKind.Lists,
        SearchHitKind.Task => SearchGroupKind.Tasks,
        SearchHitKind.Goal => SearchGroupKind.Goals,
        SearchHitKind.Budget => SearchGroupKind.Budgets,
        SearchHitKind.InvestmentAccount or SearchHitKind.Instrument => SearchGroupKind.Portfolio,
        SearchHitKind.ReferenceItem => SearchGroupKind.References,
        SearchHitKind.InboxItem => SearchGroupKind.Inbox,
        SearchHitKind.Habit => SearchGroupKind.Habits,
        _ => SearchGroupKind.Entries
    };

    public static string KeyOf(SearchGroupKind group) => group.ToString().ToLowerInvariant();

    public static SearchGroupKind? FromKey(string key)
    {
        foreach (var group in Enum.GetValues<SearchGroupKind>())
        {
            if (KeyOf(group).Equals(key, StringComparison.OrdinalIgnoreCase))
            {
                return group;
            }
        }

        return null;
    }
}
