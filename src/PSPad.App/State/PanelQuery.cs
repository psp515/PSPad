namespace PSPad.App.State;

public static class PanelQuery
{
    public static string Without(string uri) => QueryString.Keep(uri, "day", "year");
}
