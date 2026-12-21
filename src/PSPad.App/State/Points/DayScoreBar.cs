namespace PSPad.App.State.Points;

public sealed record DayScoreBar(DateOnly Day, int Result, double X, double Y, double Width, double Height, bool IsToday)
{
    public bool Up => Result > 0;
}
