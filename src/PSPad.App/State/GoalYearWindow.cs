namespace PSPad.App.State;

public static class GoalYearWindow
{
    public static IReadOnlyList<int> Around(IReadOnlyList<int> years, int chosen, int size = 5)
    {
        var index = years.ToList().IndexOf(chosen);
        if (index < 0)
        {
            index = years.Count - 1;
        }

        var start = Math.Clamp(index - 2, 0, Math.Max(0, years.Count - size));
        return [.. years.Skip(start).Take(size)];
    }

    public static bool LeavesOut(IReadOnlyList<int> years, int chosen, int year) => !Around(years, chosen).Contains(year);
}
