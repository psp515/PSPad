using PSPad.App.State;
using PSPad.Module.Presentation.ListViews;
using PSPad.Module.Tasks.Areas;
using PSPad.Module.Tasks.Lists;
using PSPad.Module.Tasks.Recurrence;
using PSPad.Module.Tasks.Tasks;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State;

[UnitTest]
public class AreaOverviewTests
{
    static readonly Guid Me = Guid.NewGuid();
    static readonly Guid Owner = Guid.NewGuid();
    static readonly DateTimeOffset Start = new(2026, 9, 1, 8, 0, 0, TimeSpan.Zero);
    static readonly DateOnly Today = new(2026, 9, 16);
    static readonly DateOnly WeekStart = new(2026, 9, 14);
    static readonly TimeZoneInfo Utc = TimeZoneInfo.Utc;

    [Fact]
    public void OpenCountsOnlyUnfinishedTasksOfTheArea()
    {
        var home = NewArea("Home", 0);
        var work = NewArea("Work", 1);
        var shopping = NewList(Home(home), "Zakupy");
        var sprint = NewList(Home(work), "Sprint");
        var open = NewTask(shopping, "Milk");
        var finished = Completed(NewTask(shopping, "Bread"), Today);
        var elsewhere = NewTask(sprint, "Ship");

        var overview = Build([home, work], [shopping, sprint], [open, finished, elsewhere]);

        Assert.Equal(1, Row(overview, home).Open);
        Assert.Equal(1, Row(overview, work).Open);
    }

    [Fact]
    public void OverdueAndDueTodayComeFromTheTodayRule()
    {
        var home = NewArea("Home", 0);
        var list = NewList(Home(home), "Zakupy");
        var late = Due(NewTask(list, "Late"), Today.AddDays(-2));
        var now = Due(NewTask(list, "Now"), Today);
        var later = Due(NewTask(list, "Later"), Today.AddDays(3));

        var row = Row(Build([home], [list], [late, now, later]), home);

        Assert.Equal(1, row.Overdue);
        Assert.Equal(1, row.DueToday);
        Assert.Equal(3, row.Open);
    }

    [Fact]
    public void ARecurringTaskIsDueTodayAndNeverOverdue()
    {
        var home = NewArea("Home", 0);
        var list = NewList(Home(home), "Zakupy");
        var repeat = Repeating(NewTask(list, "Water"), RecurrenceRule.Daily(Today.AddDays(-5)));

        var row = Row(Build([home], [list], [repeat]), home);

        Assert.Equal(0, row.Overdue);
        Assert.Equal(1, row.DueToday);
        Assert.Equal(1, row.Open);
    }

    [Fact]
    public void ARecurringTaskThatEndedIsNotOpen()
    {
        var home = NewArea("Home", 0);
        var list = NewList(Home(home), "Zakupy");
        var ended = Due(Repeating(NewTask(list, "Water"), RecurrenceRule.Daily(Today.AddDays(-9))), Today.AddDays(-1));

        var row = Row(Build([home], [list], [ended]), home);

        Assert.Equal(0, row.Open);
    }

    [Fact]
    public void OneTimeCompletionsCountInTheWeekAndMonthRanges()
    {
        var home = NewArea("Home", 0);
        var list = NewList(Home(home), "Zakupy");
        var thisWeek = Completed(NewTask(list, "A"), Today.AddDays(-1));
        var earlierMonth = Completed(NewTask(list, "B"), new DateOnly(2026, 9, 3));
        var lastMonth = Completed(NewTask(list, "C"), new DateOnly(2026, 8, 31));

        var row = Row(Build([home], [list], [thisWeek, earlierMonth, lastMonth]), home);

        Assert.Equal(1, row.DoneThisWeek);
        Assert.Equal(2, row.DoneThisMonth);
    }

    [Fact]
    public void RecurringCompletedDaysCountEachDay()
    {
        var home = NewArea("Home", 0);
        var list = NewList(Home(home), "Zakupy");
        var repeat = Repeating(NewTask(list, "Water"), RecurrenceRule.Daily(new DateOnly(2026, 9, 1)));
        CompleteDay(repeat, Today);
        CompleteDay(repeat, Today.AddDays(-1));
        CompleteDay(repeat, new DateOnly(2026, 9, 5));

        var row = Row(Build([home], [list], [repeat]), home);

        Assert.Equal(2, row.DoneThisWeek);
        Assert.Equal(3, row.DoneThisMonth);
    }

    [Fact]
    public void ACompletionIsDatedInTheUsersZone()
    {
        var warsaw = TimeZoneInfo.CreateCustomTimeZone("plus2", TimeSpan.FromHours(2), "plus2", "plus2");
        var home = NewArea("Home", 0);
        var list = NewList(Home(home), "Zakupy");
        var task = NewTask(list, "Late night");
        task.ApplyAll(TodoTask.Decide(
            task, new CompleteTask(Guid.NewGuid(), Me, task.Id), new DateTimeOffset(2026, 9, 13, 23, 30, 0, TimeSpan.Zero)));

        var row = Row(Build([home], [list], [task], warsaw), home);

        Assert.Equal(1, row.DoneThisWeek);
    }

    [Fact]
    public void DeletedTasksAndAreasAreIgnored()
    {
        var home = NewArea("Home", 0);
        var gone = NewArea("Gone", 1);
        gone.Apply(new AreaDeleted(gone.Id, Me, Start));
        var list = NewList(Home(home), "Zakupy");
        var deleted = NewTask(list, "Old");
        deleted.Apply(new TaskDeleted(deleted.Id, Me, Start, "Old"));

        var overview = Build([home, gone], [list], [deleted, NewTask(list, "Live")]);

        Assert.Equal([home.Id], overview.Areas.Select(row => row.AreaId));
        Assert.Equal(1, overview.Areas[0].Open);
    }

    [Fact]
    public void ReferenceListsAreNotCounted()
    {
        var home = NewArea("Home", 0);
        var tasks = NewList(Home(home), "Zakupy");
        var reference = NewList(Home(home), "Wifi", ListKind.Reference);

        var row = Row(Build([home], [tasks, reference], []), home);

        Assert.Equal(1, row.Lists);
    }

    [Fact]
    public void ASharedListGetsItsOwnRowAfterTheAreas()
    {
        var home = NewArea("Home", 0);
        var shared = NewMemberList("Errands");
        var task = NewTask(shared, "Pick up");

        var overview = Build([home], [shared], [task]);

        Assert.Equal([home.Id, SharedWithMe.AreaId], overview.Areas.Select(row => row.AreaId));
        Assert.Equal("Shared", overview.Areas[1].Name);
        Assert.Equal(1, overview.Areas[1].Open);
        Assert.Equal(1, overview.Areas[1].Lists);
    }

    [Fact]
    public void NoSharedRowWithoutSharedLists()
    {
        var home = NewArea("Home", 0);

        var overview = Build([home], [], []);

        Assert.Single(overview.Areas);
    }

    [Fact]
    public void AreasFollowPositionOrder()
    {
        var second = NewArea("Second", 1);
        var first = NewArea("First", 0);

        var overview = Build([second, first], [], []);

        Assert.Equal(["First", "Second"], overview.Areas.Select(row => row.Name));
    }

    [Fact]
    public void TotalsSumTheRows()
    {
        var home = NewArea("Home", 0);
        var work = NewArea("Work", 1);
        var shopping = NewList(Home(home), "Zakupy");
        var sprint = NewList(Home(work), "Sprint");
        var shared = NewMemberList("Errands");
        var tasks = new[]
        {
            Due(NewTask(shopping, "A"), Today.AddDays(-1)),
            Due(NewTask(sprint, "B"), Today),
            Completed(NewTask(shared, "C"), Today),
            NewTask(shared, "D"),
        };

        var total = Build([home, work], [shopping, sprint, shared], tasks).Total;

        Assert.Equal(Guid.Empty, total.AreaId);
        Assert.Equal("", total.Name);
        Assert.Equal(3, total.Lists);
        Assert.Equal(3, total.Open);
        Assert.Equal(1, total.Overdue);
        Assert.Equal(1, total.DueToday);
        Assert.Equal(1, total.DoneThisWeek);
        Assert.Equal(1, total.DoneThisMonth);
    }

    static AreaOverview Build(
        Area[] areas, TaskList[] lists, IEnumerable<TodoTask> tasks, TimeZoneInfo? zone = null)
    {
        var placement = ListPlacement.For(Me, areas, lists, [], []);
        return AreaOverview.For(placement, areas, tasks, Today, zone ?? Utc, WeekStart, "Shared");
    }

    static AreaSummary Row(AreaOverview overview, Area area) => overview.Areas.Single(row => row.AreaId == area.Id);

    static Guid Home(Area area) => area.Id;

    static Area NewArea(string name, int position)
    {
        var area = new Area();
        area.ApplyAll(Area.Decide(null, new CreateArea(Guid.NewGuid(), Me, Guid.NewGuid(), name, position), Start));
        return area;
    }

    static TaskList NewList(Guid areaId, string name, ListKind kind = ListKind.Tasks)
    {
        var list = new TaskList();
        list.ApplyAll(TaskList.Decide(
            null, new CreateTaskList(Guid.NewGuid(), Me, Guid.NewGuid(), areaId, name, kind), Start));
        return list;
    }

    static TaskList NewMemberList(string name)
    {
        var list = new TaskList();
        list.ApplyAll(TaskList.Decide(
            null, new CreateTaskList(Guid.NewGuid(), Owner, Guid.NewGuid(), Guid.NewGuid(), name), Start));
        list.Apply(new TaskListShared(list.Id, Owner, Start, "k3Jv9s2mQ0x7b1nR4tYw8eZa", "Owner"));
        list.Apply(new TaskListJoined(list.Id, Owner, Start, Me, "Member"));
        return list;
    }

    static TodoTask NewTask(TaskList list, string name)
    {
        var task = new TodoTask();
        task.ApplyAll(TodoTask.Decide(
            null, new CreateTask(Guid.NewGuid(), Me, Guid.NewGuid(), list.Id, name), Start));
        return task;
    }

    static TodoTask Due(TodoTask task, DateOnly day)
    {
        task.ApplyAll(TodoTask.Decide(task, new SetTaskDueDate(Guid.NewGuid(), Me, task.Id, day), Start));
        return task;
    }

    static TodoTask Repeating(TodoTask task, RecurrenceRule rule)
    {
        task.ApplyAll(TodoTask.Decide(task, new SetTaskRecurrence(Guid.NewGuid(), Me, task.Id, rule), Start));
        return task;
    }

    static TodoTask Completed(TodoTask task, DateOnly day)
    {
        task.ApplyAll(TodoTask.Decide(
            task, new CompleteTask(Guid.NewGuid(), Me, task.Id), new DateTimeOffset(day, new TimeOnly(12, 0), TimeSpan.Zero)));
        return task;
    }

    static void CompleteDay(TodoTask task, DateOnly day) =>
        task.ApplyAll(TodoTask.Decide(task, new CompleteOccurrence(Guid.NewGuid(), Me, task.Id, day, true), Start));
}
