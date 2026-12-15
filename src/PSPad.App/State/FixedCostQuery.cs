namespace PSPad.App.State;

public static class FixedCostQuery
{
    const string Open = "fixedcost";
    const string NewCost = "new";
    const string Budget = "costbudget";
    const string PaidBy = "paidby";

    public static Guid? From(string uri) =>
        Guid.TryParse(QueryString.Value(uri, Open), out var id) ? id : null;

    public static (Guid BudgetId, Guid? TaskId)? NewFrom(string uri)
    {
        if (QueryString.Value(uri, Open) != NewCost || !Guid.TryParse(QueryString.Value(uri, Budget), out var budgetId))
        {
            return null;
        }

        return (budgetId, Guid.TryParse(QueryString.Value(uri, PaidBy), out var taskId) ? taskId : null);
    }

    public static string For(string uri, Guid fixedCostId) => $"{QueryString.Without(uri)}?{Open}={fixedCostId}";

    public static string ForNew(string uri, Guid budgetId, Guid? taskId = null) =>
        $"{QueryString.Without(uri)}?{Open}={NewCost}&{Budget}={budgetId}" + (taskId is { } task ? $"&{PaidBy}={task}" : "");
}
