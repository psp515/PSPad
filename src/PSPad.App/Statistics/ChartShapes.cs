namespace PSPad.App.Statistics;

public static class ChartShapes
{
    public static ChartShape Of(IEnumerable<int> values) => values.Count(value => value != 0) switch
    {
        0 => ChartShape.Nothing,
        1 => ChartShape.OnePoint,
        _ => ChartShape.Enough
    };
}
