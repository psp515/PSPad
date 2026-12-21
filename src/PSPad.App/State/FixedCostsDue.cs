namespace PSPad.App.State;

public sealed record FixedCostsDue(IReadOnlyList<FixedCostRow> Rows, int Unrecorded, int Total)
{
    public const int Shown = 3;

    public bool Hidden => Total == 0;

    public bool AllRecorded => Total > 0 && Unrecorded == 0;

    public static FixedCostsDue Of(FixedCostRows rows)
    {
        var open = rows.Expenses.Concat(rows.Income)
            .Where(row => row.Recorded is null)
            .OrderBy(row => row.Due ?? DateOnly.MaxValue)
            .ThenBy(row => row.Cost.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        return new FixedCostsDue([.. open.Take(Shown)], open.Count, rows.Count);
    }

    public static bool Ticks(FixedCostRow row, DateOnly today) => row.Task switch
    {
        null => false,
        { IsRecurring: true } task => task.OpenOn(today),
        { } task => task.CompletedAt is null
    };
}
