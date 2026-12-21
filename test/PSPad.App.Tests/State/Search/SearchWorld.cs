using Microsoft.Extensions.Logging.Abstractions;
using PSPad.Abstractions;
using PSPad.App.State.Replica;
using PSPad.App.State.Search;
using PSPad.Module.Investments.Accounts;
using PSPad.Module.Investments.Instruments;
using PSPad.Module.Investments.Operations;
using PSPad.Module.Money.Budgets;
using PSPad.Module.Money.Entries;
using PSPad.Module.Presentation.AreaViews;
using PSPad.Module.Presentation.ListViews;
using PSPad.Module.Tasks.Areas;
using PSPad.Module.Tasks.Goals;
using PSPad.Module.Tasks.Inbox;
using PSPad.Module.Tasks.Lists;
using PSPad.Module.Tasks.Points;
using PSPad.Module.Tasks.References;
using PSPad.Module.Tasks.Tasks;
using Money = PSPad.Module.Money.Money;

namespace PSPad.App.Tests.State.Search;

public sealed class SearchWorld
{
    public static readonly Guid User = Guid.NewGuid();
    public static readonly DateOnly Today = new(2026, 12, 21);
    public static readonly DateTimeOffset Now = new(2026, 12, 21, 9, 0, 0, TimeSpan.Zero);

    readonly InMemoryReplica _replica;
    readonly Guid _searcher;

    public SearchIndex Index { get; }

    public ReplicaSearch Search { get; }

    public SearchWorld(params ISearchSource[] extraSources) : this(new InMemoryReplica(), extraSources)
    {
    }

    public SearchWorld(InMemoryReplica replica, params ISearchSource[] extraSources) : this(replica, User, extraSources)
    {
    }

    public SearchWorld(InMemoryReplica replica, Guid searcher, params ISearchSource[] extraSources)
    {
        _replica = replica;
        _searcher = searcher;
        var paths = new ListPathsLoader(Store<Area>(), Store<TaskList>(), Store<AreaView>(), Store<ListView>());

        Index = new SearchIndex(
        [
            new AreaSearchSource(Store<Area>()),
            new ListSearchSource(paths),
            new TaskSearchSource(paths, Store<TodoTask>()),
            new GoalSearchSource(Store<Goal>()),
            new BudgetSearchSource(Store<Budget>()),
            new PortfolioSearchSource(Store<InvestmentAccount>(), Store<InvestmentOperation>(), Store<Instrument>()),
            new ReferenceItemSearchSource(paths, Store<ReferenceItem>()),
            new InboxSearchSource(Store<Inbox>()),
            new HabitSearchSource(Store<Habit>()),
            new EntrySearchSource(Store<Budget>(), Store<MoneyEntry>()),
            .. extraSources
        ], NullLogger<SearchIndex>.Instance);

        Search = new ReplicaSearch(Index);
    }

    public async Task<IReadOnlyList<SearchHit>> FindAsync(string text, bool finished = false) =>
        [.. (await ResultsAsync(text, finished)).Groups.SelectMany(group => group.Hits)];

    public Task<SearchResults> ResultsAsync(string text, bool finished = false) => Search.FindAsync(
        new SearchScope(_searcher, Today, "Shared with me"), SearchQuery.Empty.WithText(text).WithFinished(finished));

    public T Save<T>(T document) where T : Aggregate
    {
        _replica.SaveAsync(document).GetAwaiter().GetResult();
        Index.Invalidate();
        return document;
    }

    public Area Area(string name)
    {
        var area = new Area();
        area.ApplyAll(Module.Tasks.Areas.Area.Decide(null, new CreateArea(Guid.NewGuid(), User, Guid.NewGuid(), name, 0), Now));
        return Save(area);
    }

    public TaskList List(Area area, string name, ListKind kind = ListKind.Tasks)
    {
        var list = new TaskList();
        list.ApplyAll(TaskList.Decide(null, new CreateTaskList(Guid.NewGuid(), User, Guid.NewGuid(), area.Id, name, kind), Now));
        return Save(list);
    }

    public TodoTask Task(TaskList list, string name)
    {
        var task = new TodoTask();
        task.ApplyAll(TodoTask.Decide(null, new CreateTask(Guid.NewGuid(), User, Guid.NewGuid(), list.Id, name), Now));
        return Save(task);
    }

    public TodoTask Change(TodoTask task, Func<Guid, ICommand> command)
    {
        task.ApplyAll(TodoTask.Decide(task, command(task.Id), Now));
        return Save(task);
    }

    public ReferenceItem Item(TaskList list, string name)
    {
        var item = new ReferenceItem();
        item.ApplyAll(ReferenceItem.Decide(null, new CreateReferenceItem(Guid.NewGuid(), User, Guid.NewGuid(), list.Id, name, 0), Now));
        return Save(item);
    }

    public Goal Goal(string name, GoalStatus status = GoalStatus.InProgress)
    {
        var goal = new Goal();
        goal.ApplyAll(Module.Tasks.Goals.Goal.Decide(null, new CreateGoal(Guid.NewGuid(), User, Guid.NewGuid(), name), Now));

        if (status != GoalStatus.InProgress)
        {
            goal.ApplyAll(Module.Tasks.Goals.Goal.Decide(goal, new SetGoalStatus(Guid.NewGuid(), User, goal.Id, status), Now));
        }

        return Save(goal);
    }

    public Budget Budget(string name)
    {
        var budget = new Budget();
        budget.ApplyAll(Module.Money.Budgets.Budget.Decide(null, new CreateBudget(Guid.NewGuid(), User, Guid.NewGuid(), name), Now));
        return Save(budget);
    }

    public Budget Archive(Budget budget)
    {
        budget.ApplyAll(Module.Money.Budgets.Budget.Decide(budget, new ArchiveBudget(Guid.NewGuid(), User, budget.Id), Now));
        return Save(budget);
    }

    public MoneyEntry Expense(Budget budget, string name, string category = "Food", string? note = null)
    {
        var entry = new MoneyEntry();
        entry.ApplyAll(MoneyEntry.Decide(
            null, budget,
            new RecordExpense(Guid.NewGuid(), User, Guid.NewGuid(), budget.Id, name, category, new Money(12.5m, "PLN", 1m, Today), Today, note),
            Now));
        return Save(entry);
    }

    public MoneyEntry Return(Budget budget, MoneyEntry purchase)
    {
        var entry = new MoneyEntry();
        entry.ApplyAll(MoneyEntry.DecideReturn(
            null, purchase, budget, [purchase],
            new RecordReturn(Guid.NewGuid(), User, Guid.NewGuid(), purchase.Id, 5m, Today, null), Now));
        return Save(entry);
    }

    public InvestmentAccount Account(string name, string? number = null)
    {
        var account = new InvestmentAccount();
        account.ApplyAll(InvestmentAccount.Decide(
            null, new CreateInvestmentAccount(Guid.NewGuid(), User, Guid.NewGuid(), name, "EUR", Broker.Xtb, number), Now));
        return Save(account);
    }

    public InvestmentAccount Change(InvestmentAccount account, Func<Guid, ICommand> command)
    {
        account.ApplyAll(InvestmentAccount.Decide(account, command(account.Id), Now));
        return Save(account);
    }

    public void Buy(InvestmentAccount account, string ticker)
    {
        var operation = new InvestmentOperation();
        operation.ApplyAll(InvestmentOperation.Decide(
            null, account,
            new RecordInvestmentOperation(
                Guid.NewGuid(), User, Guid.NewGuid(), account.Id, OperationKind.Buy, Now, ticker, 2m, 100m,
                new Money(200m, "EUR", 4.3m, Today), null, OperationSource.Manual, null, null),
            Now));
        Save(operation);
    }

    public void Instrument(string ticker, string name)
    {
        var instrument = new Instrument();
        instrument.ApplyAll(Module.Investments.Instruments.Instrument.Decide(
            null, new EnsureInstrument(Guid.NewGuid(), User, ticker, name), Now));
        Save(instrument);
    }

    public Guid Capture(string text)
    {
        var inbox = new Inbox();
        var itemId = Guid.NewGuid();
        inbox.ApplyAll(Inbox.Decide(null, new CreateInbox(Guid.NewGuid(), User, Guid.NewGuid()), Now));
        inbox.ApplyAll(Inbox.Decide(inbox, new CaptureToInbox(Guid.NewGuid(), User, inbox.Id, itemId, text), Now));
        Save(inbox);
        return itemId;
    }

    public Habit Habit(string name)
    {
        var habit = new Habit();
        habit.ApplyAll(Module.Tasks.Points.Habit.Decide(null, new CreateHabit(Guid.NewGuid(), User, Guid.NewGuid(), name, 5, false), Now));
        return Save(habit);
    }

    ReplicaDocumentStore<T> Store<T>() where T : Aggregate => new(_replica);
}
