using System.Globalization;
using Microsoft.Extensions.Localization;
using PSPad.App.Resources;
using PSPad.Module.Tasks.Tasks;

namespace PSPad.App.State;

public static class FixedCostText
{
    public static string Day(DateOnly day) => day.ToString("d MMM", CultureInfo.CurrentCulture);

    public static string Month(DateOnly day) => day.ToString("MMMM", CultureInfo.CurrentCulture);

    public static string? Schedule(TodoTask task, IStringLocalizer<BudgetsStrings> text, IStringLocalizer<TasksStrings> tasks) =>
        task.IsRecurring ? RecurrenceText.Describe(task.Recurrence, tasks)
        : task.DueOn is { } due ? text["FixedOneTime", Day(due)].Value
        : null;
}
