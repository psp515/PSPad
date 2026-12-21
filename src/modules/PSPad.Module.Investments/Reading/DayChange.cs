namespace PSPad.Module.Investments.Reading;

public sealed record DayChange(decimal Change, decimal Previous, int Counted, int Open, bool Moved)
{
    public decimal? Share => Previous > 0 ? Change / Previous : null;

    public bool Shown => Counted > 0 && Moved;
}
