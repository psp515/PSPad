namespace PSPad.Api.Quotes;

public sealed class QuoteSplitDocument
{
    public DateOnly On { get; set; }

    public int Numerator { get; set; }

    public int Denominator { get; set; }
}
