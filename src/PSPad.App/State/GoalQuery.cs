using System.Globalization;

namespace PSPad.App.State;

public static class GoalQuery
{
    const string NewGoal = "new";
    const string DueFormat = "yyyy-MM-dd";

    public static Guid? From(string uri) =>
        Guid.TryParse(QueryString.Value(uri, "goal"), out var id) ? id : null;

    public static bool IsNew(string uri) => QueryString.Value(uri, "goal") == NewGoal;

    public static DateOnly? NewGoalDueFrom(string uri) =>
        IsNew(uri) && DateOnly.TryParseExact(QueryString.Value(uri, "due"), DueFormat,
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var due)
            ? due
            : null;

    public static string ForNew(string uri, DateOnly? dueOn = null) =>
        With(uri, $"goal={NewGoal}"
            + (dueOn is { } due ? $"&due={due.ToString(DueFormat, CultureInfo.InvariantCulture)}" : ""));

    public static string For(string uri, Guid goalId) => With(uri, $"goal={goalId}");

    public static int Year(string uri, IReadOnlyList<int> years, int currentYear) =>
        int.TryParse(QueryString.Value(uri, "year"), NumberStyles.None, CultureInfo.InvariantCulture, out var year)
        && years.Contains(year)
            ? year
            : currentYear;

    public static string ForYear(string uri, int year, int currentYear) =>
        year == currentYear
            ? QueryString.Without(uri)
            : $"{QueryString.Without(uri)}?year={year.ToString(CultureInfo.InvariantCulture)}";

    public static string List(int year, int currentYear) => WithYear("/goals", year, currentYear);

    public static string Page(Guid goalId, int year, int currentYear) => WithYear($"/goals/{goalId}", year, currentYear);

    public static string ListFrom(string uri, int currentYear) =>
        int.TryParse(QueryString.Value(uri, "year"), NumberStyles.None, CultureInfo.InvariantCulture, out var year)
            ? List(year, currentYear)
            : List(currentYear, currentYear);

    static string WithYear(string path, int year, int currentYear) =>
        year == currentYear ? path : $"{path}?year={year.ToString(CultureInfo.InvariantCulture)}";

    static string With(string uri, string query)
    {
        var kept = QueryString.Keep(uri, "year");
        return $"{kept}{(kept.Contains('?') ? '&' : '?')}{query}";
    }
}
