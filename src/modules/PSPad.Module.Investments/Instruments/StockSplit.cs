namespace PSPad.Module.Investments.Instruments;

public sealed record StockSplit(DateOnly On, int Numerator, int Denominator)
{
    public const int MaxRatio = 1000;

    public decimal Factor => (decimal)Numerator / Denominator;
}
