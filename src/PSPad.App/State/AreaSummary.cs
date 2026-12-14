namespace PSPad.App.State;

public sealed record AreaSummary(
    Guid AreaId, string Name, int Lists, int Open, int Overdue, int DueToday, int DoneThisWeek, int DoneThisMonth);
