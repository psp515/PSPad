namespace PSPad.App.State.Points;

public static class PointsText
{
    public static string Signed(int points) => points.ToString("+0;−0;0");

    public static string Figure(int points) => points.ToString("0;−0;0");
}
