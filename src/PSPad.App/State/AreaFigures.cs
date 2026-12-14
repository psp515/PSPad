namespace PSPad.App.State;

public sealed record AreaFigures(
    Guid AreaId, string Name, int Lists, int Open, int Overdue, int DueToday, int DoneThisWeek, int DoneThisMonth);
