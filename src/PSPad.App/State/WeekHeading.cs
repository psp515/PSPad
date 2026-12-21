using System.Globalization;
using Microsoft.Extensions.Localization;
using PSPad.App.Localization;
using PSPad.App.Resources;

namespace PSPad.App.State;

public static class WeekHeading
{
    public static string Label(DateOnly day, DateOnly today, IStringLocalizer<SharedStrings> shared) =>
        IsNear(day, today)
            ? $"{DueDayText.Describe(day, today, shared)} · {day.ToString("ddd, d MMM")}"
            : ShortTitle(day, today);

    public static string ShortTitle(DateOnly day, DateOnly today) =>
        day.ToString(day.Year == today.Year ? "ddd, d MMM" : "ddd, d MMM yyyy");

    public static string LongTitle(DateOnly day, DateOnly today) =>
        day.ToString(day.Year == today.Year ? "dddd, d MMMM" : "dddd, d MMMM yyyy");

    public static string Caption(DateOnly day, DateOnly today, int toDo, IStringLocalizer<SharedStrings> shared, IStringLocalizer<TodayStrings> text)
    {
        var week = text["WeekNumber", ISOWeek.GetWeekOfYear(day.ToDateTime(TimeOnly.MinValue))].Value;
        string?[] parts =
        [
            IsNear(day, today) ? DueDayText.Describe(day, today, shared) : null,
            week,
            day >= today ? text.Plural(toDo, "ToDo") : null,
        ];
        return string.Join(" · ", parts.OfType<string>());
    }

    static bool IsNear(DateOnly day, DateOnly today) => Math.Abs(day.DayNumber - today.DayNumber) <= 1;
}
