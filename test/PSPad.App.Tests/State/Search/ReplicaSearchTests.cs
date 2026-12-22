using PSPad.App.State.Search;
using PSPad.Module.Investments.Accounts;
using PSPad.Module.Tasks.Areas;
using PSPad.Module.Tasks.Goals;
using PSPad.Module.Tasks.Lists;
using PSPad.Module.Tasks.References;
using PSPad.Module.Tasks.Tasks;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State.Search;

[UnitTest]
public class ReplicaSearchTests
{
    static readonly Guid User = SearchWorld.User;

    readonly SearchWorld _world = new();

    [Fact]
    public async Task AnEmptyQueryFindsNothing()
    {
        _world.Area("Dom");

        Assert.Empty(await _world.FindAsync("   "));
    }

    [Fact]
    public async Task AnAreaOpensItsBoard()
    {
        var area = _world.Area("Dom");

        var hit = Assert.Single(await _world.FindAsync("dom"));

        Assert.Equal(SearchHitKind.Area, hit.Kind);
        Assert.Equal($"/areas/{area.Id}", hit.Href);
    }

    [Fact]
    public async Task AListCarriesItsAreaAndOpensItsPage()
    {
        var list = _world.List(_world.Area("Dom"), "Remont");

        var hit = Assert.Single(await _world.FindAsync("remo"));

        Assert.Equal(SearchHitKind.List, hit.Kind);
        Assert.Equal("Dom", hit.Path);
        Assert.Equal($"/lists/{list.Id}", hit.Href);
    }

    [Fact]
    public async Task ATaskCarriesItsPathAndOpensItsPanelOnItsList()
    {
        var list = _world.List(_world.Area("Dom"), "Remont");
        var task = _world.Task(list, "Kupić farbę");

        var hit = Assert.Single(await _world.FindAsync("FARB"));

        Assert.Equal(SearchHitKind.Task, hit.Kind);
        Assert.Equal("Dom › Remont", hit.Path);
        Assert.Equal($"/lists/{list.Id}?task={task.Id}", hit.Href);
    }

    [Fact]
    public async Task ATaskIsFoundByAStepAndByItsDescription()
    {
        var task = _world.Task(_world.List(_world.Area("Dom"), "Remont"), "Kuchnia");
        _world.Change(task, id => new AddStep(Guid.NewGuid(), User, id, Guid.NewGuid(), "Zamówić blat"));
        _world.Change(task, id => new SetTaskDescription(Guid.NewGuid(), User, id, "Wycena od stolarza"));

        Assert.Equal("Zamówić blat", Assert.Single(await _world.FindAsync("blat")).Snippet!.Text);
        Assert.Equal("Wycena od stolarza", Assert.Single(await _world.FindAsync("stolarz")).Snippet!.Text);
    }

    [Fact]
    public async Task ACompletedTaskShowsOnlyWhenFinishedThingsAreAsked()
    {
        var task = _world.Task(_world.List(_world.Area("Dom"), "Remont"), "Kupić farbę");
        _world.Change(task, id => new CompleteTask(Guid.NewGuid(), User, id));

        var hidden = await _world.ResultsAsync("farb");
        var shown = await _world.FindAsync("farb", finished: true);

        Assert.Empty(hidden.Groups);
        Assert.True(hidden.FinishedWouldMatch);
        Assert.Equal(SearchFinish.Done, Assert.Single(shown).Finish);
    }

    [Fact]
    public async Task ARepeatingTaskThatEndedCountsAsFinished()
    {
        var task = _world.Task(_world.List(_world.Area("Dom"), "Remont"), "Podlać kwiaty");
        _world.Change(task, id => new SetTaskRecurrence(
            Guid.NewGuid(), User, id, PSPad.Module.Tasks.Recurrence.RecurrenceRule.Daily(SearchWorld.Today.AddDays(-30))));
        _world.Change(task, id => new SetTaskDueDate(Guid.NewGuid(), User, id, SearchWorld.Today.AddDays(-1)));

        Assert.Empty(await _world.FindAsync("kwiat"));
        Assert.Single(await _world.FindAsync("kwiat", finished: true));
    }

    [Fact]
    public async Task DeletedThingsAndTheirChildrenAreNotFound()
    {
        var area = _world.Area("Dom");
        var kept = _world.List(area, "Remont");
        var gone = _world.List(area, "Remont stary");
        var deleted = _world.Task(kept, "Remont łazienki");
        _world.Task(gone, "Remont kuchni");
        _world.Change(deleted, id => new DeleteTask(Guid.NewGuid(), User, id));
        gone.ApplyAll(TaskList.Decide(gone, new DeleteTaskList(Guid.NewGuid(), User, gone.Id), SearchWorld.Now));
        _world.Save(gone);

        Assert.Equal(["Remont"], (await _world.FindAsync("remont")).Select(hit => hit.Name.Text));
    }

    [Fact]
    public async Task NothingUnderADeletedAreaIsFound()
    {
        var area = _world.Area("Dom");
        _world.Task(_world.List(area, "Remont"), "Remont kuchni");
        area.ApplyAll(Area.Decide(area, new DeleteArea(Guid.NewGuid(), User, area.Id), SearchWorld.Now));
        _world.Save(area);

        Assert.Empty(await _world.FindAsync("remont"));
        Assert.Empty(await _world.FindAsync("dom"));
    }

    [Fact]
    public async Task AReferenceItemIsFoundByNameAndByAFieldValue()
    {
        var list = _world.List(_world.Area("Workshop"), "Filaments", ListKind.Reference);
        var item = _world.Item(list, "PLA Black");
        item.ApplyAll(ReferenceItem.Decide(
            item, new AddReferenceField(Guid.NewGuid(), User, item.Id, Guid.NewGuid(), "Nozzle", "215 degrees", null),
            SearchWorld.Now));
        _world.Save(item);

        var byName = Assert.Single(await _world.FindAsync("pla"));
        var byField = Assert.Single(await _world.FindAsync("215"));

        Assert.Equal(SearchHitKind.ReferenceItem, byName.Kind);
        Assert.Equal("Workshop › Filaments", byName.Path);
        Assert.Equal($"/lists/{list.Id}?item={item.Id}", byName.Href);
        Assert.Equal("215 degrees", byField.Snippet!.Text);
    }

    [Fact]
    public async Task AGoalOpensItsPageAndAClosedOneIsFinished()
    {
        var open = _world.Goal("Read more");
        _world.Goal("Read faster", GoalStatus.Achieved);
        _world.Goal("Read daily", GoalStatus.NotAchieved);

        var hit = Assert.Single(await _world.FindAsync("read"));
        var all = await _world.FindAsync("read", finished: true);

        Assert.Equal($"/goals/{open.Id}", hit.Href);
        Assert.Equal(
            [SearchFinish.None, SearchFinish.Achieved, SearchFinish.NotAchieved],
            all.Select(found => found.Finish).Order());
    }

    [Fact]
    public async Task ABudgetOpensItsPageAndAnArchivedOneIsFinished()
    {
        var budget = _world.Budget("Home budget");
        _world.Archive(_world.Budget("Home 2024"));

        var hit = Assert.Single(await _world.FindAsync("home"));

        Assert.Equal(SearchHitKind.Budget, hit.Kind);
        Assert.Equal($"/budgets/{budget.Id}", hit.Href);
        Assert.Equal(2, (await _world.FindAsync("home", finished: true)).Count);
    }

    [Fact]
    public async Task ABudgetEntryIsFoundByNameCategoryAndNoteAndOpensItsPanel()
    {
        var budget = _world.Budget("Home budget");
        var entry = _world.Expense(budget, "Bread", "Food", "from the corner bakery");

        var hit = Assert.Single(await _world.FindAsync("bread"));

        Assert.Equal(SearchHitKind.Entry, hit.Kind);
        Assert.StartsWith("Home budget · ", hit.Path);
        Assert.Equal($"/budgets/{budget.Id}/entries?entry={entry.Id}", hit.Href);
        Assert.Single(await _world.FindAsync("food"));
        Assert.Single(await _world.FindAsync("bakery"));
    }

    [Fact]
    public async Task AReturnOpensTheReturnPanel()
    {
        var budget = _world.Budget("Home budget");
        var refund = _world.Return(budget, _world.Expense(budget, "Kettle"));

        var hits = await _world.FindAsync("kettle");

        Assert.Contains(hits, hit => hit.Href == $"/budgets/{budget.Id}/entries?return={refund.Id}");
    }

    [Fact]
    public async Task AnInvestmentAccountIsFoundByNameAndNumber()
    {
        var account = _world.Account("Retirement", "51234567");

        var byName = Assert.Single(await _world.FindAsync("retire"));
        var byNumber = Assert.Single(await _world.FindAsync("5123"));

        Assert.Equal(SearchHitKind.InvestmentAccount, byName.Kind);
        Assert.Equal("XTB · EUR", byName.Path);
        Assert.Equal($"/investments/{account.Id}", byName.Href);
        Assert.Equal(byName.Key, byNumber.Key);
    }

    [Fact]
    public async Task AnInstrumentIsFoundOnEveryAccountThatTradedIt()
    {
        var first = _world.Account("Retirement");
        var second = _world.Account("Play money");
        _world.Instrument("VWCE.DE", "Vanguard All-World");
        _world.Buy(first, "VWCE.DE");
        _world.Buy(first, "VWCE.DE");
        _world.Buy(second, "VWCE.DE");

        var byTicker = await _world.FindAsync("vwce");
        var byName = await _world.FindAsync("vanguard");

        Assert.Equal(
            new[] { $"/investments/{first.Id}", $"/investments/{second.Id}" }.Order(),
            byTicker.Select(hit => hit.Href).Order());
        Assert.All(byTicker, hit => Assert.Equal(SearchHitKind.Instrument, hit.Kind));
        Assert.Equal(2, byName.Count);
    }

    [Fact]
    public async Task ADeletedAccountHidesItselfAndItsInstruments()
    {
        var account = _world.Account("Retirement");
        _world.Buy(account, "VWCE.DE");
        _world.Change(account, id => new DeleteInvestmentAccount(Guid.NewGuid(), User, id));

        Assert.Empty(await _world.FindAsync("vwce", finished: true));
        Assert.Empty(await _world.FindAsync("retire", finished: true));
    }

    [Fact]
    public async Task AnArchivedAccountAndItsInstrumentsAreFinished()
    {
        var account = _world.Account("Retirement");
        _world.Buy(account, "VWCE.DE");
        _world.Change(account, id => new ArchiveInvestmentAccount(Guid.NewGuid(), User, id));

        Assert.Empty(await _world.FindAsync("vwce"));
        Assert.Equal(SearchFinish.Archived, Assert.Single(await _world.FindAsync("vwce", finished: true)).Finish);
    }

    [Fact]
    public async Task AnInboxItemOpensItsPanel()
    {
        var itemId = _world.Capture("Call the plumber");

        var hit = Assert.Single(await _world.FindAsync("plumb"));

        Assert.Equal(SearchHitKind.InboxItem, hit.Kind);
        Assert.Equal($"/inbox?inbox={itemId}", hit.Href);
    }

    [Fact]
    public async Task AHabitOpensTheHabitsPage()
    {
        _world.Habit("Morning run");

        var hit = Assert.Single(await _world.FindAsync("run"));

        Assert.Equal(SearchHitKind.Habit, hit.Kind);
        Assert.Equal("/habits", hit.Href);
    }

    [Fact]
    public async Task TheGroupWithTheBestHitComesFirst()
    {
        var task = _world.Task(_world.List(_world.Area("Dom"), "Remont"), "Wymienić zamek");
        _world.Change(task, id => new AddStep(Guid.NewGuid(), User, id, Guid.NewGuid(), "Dorobić klucze"));
        _world.Expense(_world.Budget("Home budget"), "Klucze");

        var results = await _world.ResultsAsync("klucz");

        Assert.Equal([SearchGroupKind.Entries, SearchGroupKind.Tasks], results.Groups.Select(group => group.Kind));
    }

    [Fact]
    public async Task GroupsWithEquallyGoodHitsKeepTheirFixedOrderAndPreviewFiveHits()
    {
        var list = _world.List(_world.Area("Home"), "Home chores");
        foreach (var number in Enumerable.Range(1, 7))
        {
            _world.Task(list, $"Home task {number}");
        }
        _world.Budget("Home budget");

        var results = await _world.ResultsAsync("home");
        Assert.All(results.Groups, group => Assert.Equal(1, group.Hits.Min(hit => hit.Rank)));
        var tasks = results.Groups.Single(group => group.Kind == SearchGroupKind.Tasks);

        Assert.Equal(
            [SearchGroupKind.Areas, SearchGroupKind.Lists, SearchGroupKind.Tasks, SearchGroupKind.Budgets],
            results.Groups.Select(group => group.Kind));
        Assert.Equal(7, tasks.Hits.Count);
        Assert.Equal(5, tasks.Visible.Count);
        Assert.True(tasks.CanExpand);
    }

    [Fact]
    public async Task AnExpandedGroupShowsEveryHit()
    {
        var list = _world.List(_world.Area("Dom"), "Remont");
        foreach (var number in Enumerable.Range(1, 7))
        {
            _world.Task(list, $"Zadanie {number}");
        }

        var results = await _world.Search.FindAsync(
            new SearchScope(User, SearchWorld.Today, "Shared with me"),
            SearchQuery.Empty.WithText("zadanie").WithExpanded(SearchGroupKind.Tasks));

        Assert.Equal(7, Assert.Single(results.Groups).Visible.Count);
    }
}
