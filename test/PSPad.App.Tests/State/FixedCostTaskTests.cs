using PSPad.App.State;
using PSPad.App.State.Points;
using PSPad.Module.Tasks.Areas;
using PSPad.Module.Tasks.Lists;
using PSPad.Module.Tasks.Tasks;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State;

[UnitTest]
public class FixedCostTaskTests
{
    static readonly Guid User = Guid.NewGuid();
    static readonly DateOnly Today = new(2026, 12, 15);
    static readonly Area Home = NewArea();
    static readonly TaskList Bills = NewList();

    static Area NewArea()
    {
        var area = new Area();
        area.ApplyAll(Area.Decide(null, new CreateArea(Guid.NewGuid(), User, Guid.NewGuid(), "Home", 0), DateTimeOffset.UnixEpoch));
        return area;
    }

    static TaskList NewList()
    {
        var list = new TaskList();
        list.ApplyAll(TaskList.Decide(null, new CreateTaskList(Guid.NewGuid(), User, Guid.NewGuid(), Home.Id, "Bills"),
            DateTimeOffset.UnixEpoch));
        return list;
    }

    static TodoTask NewTask(string name, Guid? listId = null)
    {
        var task = new TodoTask();
        task.ApplyAll(TodoTask.Decide(null, new CreateTask(Guid.NewGuid(), User, Guid.NewGuid(), listId ?? Bills.Id, name),
            DateTimeOffset.UnixEpoch));
        return task;
    }

    static TodoTask Completed(string name)
    {
        var task = NewTask(name);
        task.ApplyAll(TodoTask.Decide(task, new CompleteTask(Guid.NewGuid(), User, task.Id, Today), DateTimeOffset.UnixEpoch));
        return task;
    }

    static TodoTask? Selected(Guid? own, Guid? preset, params TodoTask[] tasks) =>
        FixedCostTask.Selected(own, preset, LinkCandidates.From(tasks, [Bills], [Home], new Dictionary<Guid, int>(), Today),
            tasks, [Bills]);

    [Fact]
    public void An_edited_cost_keeps_its_completed_task()
    {
        var paid = Completed("Pay the fine");

        Assert.Same(paid, Selected(paid.Id, null, paid));
    }

    [Fact]
    public void A_preset_task_must_still_be_open()
    {
        var paid = Completed("Pay the fine");
        var open = NewTask("Pay the rent");

        Assert.Null(Selected(null, paid.Id, paid, open));
        Assert.Same(open, Selected(null, open.Id, paid, open));
    }

    [Fact]
    public void A_deleted_task_or_one_outside_the_lists_is_not_kept()
    {
        var deleted = NewTask("Gone");
        deleted.ApplyAll(TodoTask.Decide(deleted, new DeleteTask(Guid.NewGuid(), User, deleted.Id), DateTimeOffset.UnixEpoch));
        var elsewhere = NewTask("Elsewhere", Guid.NewGuid());

        Assert.Null(Selected(deleted.Id, null, deleted, elsewhere));
        Assert.Null(Selected(elsewhere.Id, null, deleted, elsewhere));
    }
}
