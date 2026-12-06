using PSPad.App.State.Points;
using PSPad.Module.Tasks.Areas;
using PSPad.Module.Tasks.Lists;
using PSPad.Module.Tasks.Recurrence;
using PSPad.Module.Tasks.Tasks;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State.Points;

[UnitTest]
public class LinkCandidatesTests
{
    static readonly Guid User = Guid.Parse("11111111-1111-1111-1111-111111111111");
    static readonly DateOnly Today = new(2026, 12, 3);
    static readonly Area Health = NewArea("Health");
    static readonly TaskList Training = NewList(Health.Id, "Training");

    static Area NewArea(string name)
    {
        var area = new Area();
        area.ApplyAll(Area.Decide(null, new CreateArea(Guid.NewGuid(), User, Guid.NewGuid(), name, 0), DateTimeOffset.UnixEpoch));
        return area;
    }

    static TaskList NewList(Guid areaId, string name, bool deleted = false)
    {
        var list = new TaskList();
        var id = Guid.NewGuid();
        list.ApplyAll(TaskList.Decide(null, new CreateTaskList(Guid.NewGuid(), User, id, areaId, name), DateTimeOffset.UnixEpoch));
        if (deleted)
        {
            list.ApplyAll(TaskList.Decide(list, new DeleteTaskList(Guid.NewGuid(), User, id), DateTimeOffset.UnixEpoch));
        }

        return list;
    }

    static TodoTask NewTask(string name, int minute = 0, Guid? listId = null)
    {
        var task = new TodoTask();
        var at = DateTimeOffset.UnixEpoch.AddMinutes(minute);
        task.ApplyAll(TodoTask.Decide(null, new CreateTask(Guid.NewGuid(), User, Guid.NewGuid(), listId ?? Training.Id, name), at));
        return task;
    }

    static TodoTask Due(string name, DateOnly day)
    {
        var task = NewTask(name);
        task.ApplyAll(TodoTask.Decide(task, new SetTaskDueDate(Guid.NewGuid(), User, task.Id, day), DateTimeOffset.UnixEpoch));
        return task;
    }

    static IReadOnlyList<LinkCandidate> All(IReadOnlyList<TodoTask> tasks, IReadOnlyDictionary<Guid, int>? linked = null) =>
        LinkCandidates.From(tasks, [Training], [Health], linked ?? new Dictionary<Guid, int>(), Today);

    [Fact]
    public void Candidate_shows_area_and_list_of_its_task()
    {
        var candidates = All([NewTask("Gym")]);

        Assert.Equal("Health › Training", Assert.Single(candidates).Path);
    }

    [Fact]
    public void Completed_deleted_and_orphaned_tasks_are_not_candidates()
    {
        var done = NewTask("Done");
        done.ApplyAll(TodoTask.Decide(done, new CompleteTask(Guid.NewGuid(), User, done.Id, Today), DateTimeOffset.UnixEpoch));
        var deleted = NewTask("Deleted");
        deleted.ApplyAll(TodoTask.Decide(deleted, new DeleteTask(Guid.NewGuid(), User, deleted.Id), DateTimeOffset.UnixEpoch));
        var orphan = NewTask("Orphan", listId: Guid.NewGuid());

        var candidates = All([done, deleted, orphan, NewTask("Gym")]);

        Assert.Equal(["Gym"], candidates.Select(candidate => candidate.Task.Name));
    }

    [Fact]
    public void Task_due_today_and_repeating_task_say_so()
    {
        var gym = Due("Gym", Today);
        var bag = NewTask("Gym bag");
        bag.ApplyAll(TodoTask.Decide(bag, new SetTaskRecurrence(Guid.NewGuid(), User, bag.Id, RecurrenceRule.Daily(Today)), DateTimeOffset.UnixEpoch));

        var candidates = All([gym, bag]).ToDictionary(candidate => candidate.Task.Name);

        Assert.True(candidates["Gym"].DueToday);
        Assert.False(candidates["Gym"].Repeats);
        Assert.True(candidates["Gym bag"].Repeats);
    }

    [Fact]
    public void Linked_task_carries_its_points()
    {
        var dentist = NewTask("Dentist");

        var candidate = Assert.Single(All([dentist], new Dictionary<Guid, int> { [dentist.Id] = 5 }));

        Assert.Equal(5, candidate.Linked);
    }

    [Fact]
    public void Empty_search_shows_the_ten_newest_tasks()
    {
        var tasks = Enumerable.Range(0, 12).Select(minute => NewTask($"Task {minute}", minute)).ToList();

        var shown = LinkCandidates.Matching(All(tasks), "");

        Assert.Equal(LinkCandidates.Shown, shown.Count);
        Assert.Equal("Task 11", shown[0].Task.Name);
    }

    [Fact]
    public void Search_finds_tasks_by_name_ignoring_case_names_that_start_with_it_first()
    {
        var tasks = new[] { NewTask("Pack gym bag", 2), NewTask("Gym", 1), NewTask("Dentist", 3) };

        var shown = LinkCandidates.Matching(All(tasks), " GYM ");

        Assert.Equal(["Gym", "Pack gym bag"], shown.Select(candidate => candidate.Task.Name));
    }

    [Fact]
    public void Task_on_a_list_whose_area_is_deleted_shows_only_the_list_name()
    {
        var area = NewArea("Old");
        area.ApplyAll(Area.Decide(area, new DeleteArea(Guid.NewGuid(), User, area.Id), DateTimeOffset.UnixEpoch));
        var list = NewList(area.Id, "Leftovers");

        var candidates = LinkCandidates.From([NewTask("Gym", listId: list.Id)], [list], [area], new Dictionary<Guid, int>(), Today);

        Assert.Equal("Leftovers", Assert.Single(candidates).Path);
    }

    [Fact]
    public void Task_on_a_shared_list_the_person_joined_is_a_candidate_named_by_its_list()
    {
        var owner = Guid.NewGuid();
        var shared = new TaskList();
        var listId = Guid.NewGuid();
        shared.ApplyAll(TaskList.Decide(null, new CreateTaskList(Guid.NewGuid(), owner, listId, Guid.NewGuid(), "Groceries"), DateTimeOffset.UnixEpoch));
        shared.ApplyAll([new TaskListJoined(listId, owner, DateTimeOffset.UnixEpoch, User, "Me")]);
        var milk = new TodoTask();
        milk.ApplyAll(TodoTask.Decide(null, new CreateTask(Guid.NewGuid(), owner, Guid.NewGuid(), listId, "Milk"), DateTimeOffset.UnixEpoch));

        var candidate = Assert.Single(LinkCandidates.From([milk], [shared], [Health], new Dictionary<Guid, int>(), Today));

        Assert.Equal("Groceries", candidate.Path);
        Assert.True(shared.HasMember(User));
    }
}
