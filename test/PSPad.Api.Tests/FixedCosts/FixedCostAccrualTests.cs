using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using PSPad.Abstractions;
using PSPad.Api.FixedCosts;
using PSPad.Api.Tests.Statistics;
using PSPad.Api.Tests.Sync;
using PSPad.Infrastructure.Events;
using PSPad.Module.Money.Budgets;
using PSPad.Module.Money.Entries;
using PSPad.Module.Money.FixedCosts;
using PSPad.Module.Tasks.Recurrence;
using PSPad.Module.Tasks.Tasks;
using PSPad.TestInfrastructure;
using static PSPad.Api.Tests.Commands.Commands;

namespace PSPad.Api.Tests.FixedCosts;

[IntegrationTest]
[Collection(MongoCollection.Name)]
public class FixedCostAccrualTests(MongoFixture fixture)
{
    static DateOnly UtcToday => DateOnly.FromDateTime(DateTime.UtcNow.Date);

    sealed record Owner(HttpClient Client, Guid User, Guid BudgetId, Guid ListId);

    static async Task<Owner> OwnerAsync(ApiFactory factory, CancellationToken ct)
    {
        var client = factory.ClientFor(Guid.NewGuid().ToString());
        var user = await SignInAsync(client, ct);
        var budgetId = Guid.NewGuid();
        await SendAsync(client, ct, new CreateBudget(Guid.NewGuid(), user, budgetId, "Personal"));
        var listId = await StatisticsFeed.ListAsync(client, user, ct);
        return new Owner(client, user, budgetId, listId);
    }

    static async Task<Guid> LinkedTaskAsync(Owner owner, CancellationToken ct, decimal amount = 2600.10m, Guid? listId = null)
    {
        var taskId = Guid.NewGuid();
        await SendAsync(owner.Client, ct,
            new CreateTask(Guid.NewGuid(), owner.User, taskId, listId ?? owner.ListId, "Pay rent"),
            new CreateFixedCost(Guid.NewGuid(), owner.User, owner.BudgetId, taskId, CategoryKind.Expense, "Rent", "Housing", amount));
        return taskId;
    }

    static async Task<IReadOnlyList<JsonElement>> AccruedAsync(HttpClient client, CancellationToken ct) =>
        (await SyncedAsync(client, "moneyentries", ct))
            .Where(entry => entry.TryGetProperty("fixedCostId", out var link) && link.ValueKind == JsonValueKind.String)
            .ToList();

    static Guid CostOf(JsonElement entry) => entry.GetProperty("fixedCostId").GetGuid();

    static Task<IReadOnlyList<JsonElement>> EventuallyAccruedAsync(
        HttpClient client, Func<IReadOnlyList<JsonElement>, bool> until, CancellationToken ct) =>
        StatisticsFeed.EventuallyAsync(() => AccruedAsync(client, ct), until, ct);

    static async Task<IReadOnlyList<JsonElement>> AfterASentinelAsync(Owner owner, CancellationToken ct)
    {
        var sentinel = await LinkedTaskAsync(owner, ct, amount: 1m);
        await SendAsync(owner.Client, ct, new CompleteTask(Guid.NewGuid(), owner.User, sentinel));
        var sentinelCost = FixedCost.IdFor(sentinel);
        var accrued = await EventuallyAccruedAsync(owner.Client, entries => entries.Any(entry => CostOf(entry) == sentinelCost), ct);
        return accrued.Where(entry => CostOf(entry) != sentinelCost).ToList();
    }

    [Fact]
    public async Task TickingALinkedOneTimeTaskRecordsTheExpense()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        await using var factory = new ApiFactory(fixture);
        var owner = await OwnerAsync(factory, ct);
        var taskId = await LinkedTaskAsync(owner, ct);
        var on = UtcToday.AddDays(-2);

        await SendAsync(owner.Client, ct, new CompleteTask(Guid.NewGuid(), owner.User, taskId, on));

        var entry = Assert.Single(await EventuallyAccruedAsync(owner.Client, entries => entries.Count > 0, ct));
        Assert.Equal(FixedCost.IdFor(taskId), CostOf(entry));
        Assert.Equal(owner.BudgetId, entry.GetProperty("budgetId").GetGuid());
        Assert.Equal("Rent", entry.GetProperty("name").GetString());
        Assert.Equal(2600.10m, entry.GetProperty("money").GetProperty("amount").GetDecimal());
        Assert.Equal(on, DateOnly.Parse(entry.GetProperty("date").GetString()!));
    }

    [Fact]
    public async Task TickingAnOccurrenceRecordsOnePerOccurrence()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        await using var factory = new ApiFactory(fixture);
        var owner = await OwnerAsync(factory, ct);
        var taskId = await LinkedTaskAsync(owner, ct);
        await SendAsync(owner.Client, ct, new SetTaskRecurrence(Guid.NewGuid(), owner.User, taskId, RecurrenceRule.Daily(UtcToday.AddDays(-5))));

        await SendAsync(owner.Client, ct,
            new CompleteOccurrence(Guid.NewGuid(), owner.User, taskId, UtcToday.AddDays(-3), true, UtcToday.AddDays(-1)),
            new CompleteOccurrence(Guid.NewGuid(), owner.User, taskId, UtcToday.AddDays(-2), true, UtcToday));

        var entries = await EventuallyAccruedAsync(owner.Client, accrued => accrued.Count >= 2, ct);
        Assert.Equal(2, entries.Count);
        Assert.All(entries, entry => Assert.Equal(FixedCost.IdFor(taskId), CostOf(entry)));
        var datedByEntry = entries.ToDictionary(
            entry => entry.GetProperty("id").GetGuid(),
            entry => DateOnly.Parse(entry.GetProperty("date").GetString()!));
        var cost = FixedCost.IdFor(taskId);
        Assert.Equal(UtcToday.AddDays(-1), datedByEntry[FixedCost.EntryIdFor(cost, UtcToday.AddDays(-3))]);
        Assert.Equal(UtcToday, datedByEntry[FixedCost.EntryIdFor(cost, UtcToday.AddDays(-2))]);
    }

    [Fact]
    public async Task ReplayingAnAccruedCompletionRecordsNothingMore()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        await using var factory = new ApiFactory(fixture);
        var owner = await OwnerAsync(factory, ct);
        var taskId = await LinkedTaskAsync(owner, ct);
        await SendAsync(owner.Client, ct, new CompleteTask(Guid.NewGuid(), owner.User, taskId, UtcToday.AddDays(-1)));
        await EventuallyAccruedAsync(owner.Client, entries => entries.Count > 0, ct);

        using (var scope = factory.Services.CreateScope())
        {
            var task = (await scope.ServiceProvider.GetRequiredService<IDocumentStore<TodoTask>>().LoadAsync(taskId, ct))!;
            var completed = new TaskCompleted(taskId, owner.User, task.CompletedAt!.Value, task.Name, task.ListId, null) { On = UtcToday };
            var accrual = scope.ServiceProvider.GetServices<IDomainEventHandler>().OfType<FixedCostAccrual>().Single();
            await accrual.HandleAsync(new DomainEventEnvelope(1, completed), ct);
            await accrual.HandleAsync(new DomainEventEnvelope(1, completed), ct);
        }

        var entry = Assert.Single(await AfterASentinelAsync(owner, ct));
        Assert.Equal(UtcToday.AddDays(-1), DateOnly.Parse(entry.GetProperty("date").GetString()!));
    }

    [Fact]
    public async Task ATickHandledWhileTheEventChannelIsFullStillReturnsAndRecords()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        await using var factory = new ApiFactory(fixture, testServices: services =>
        {
            services.AddSingleton(provider => new JammableDispatcher(provider.GetRequiredService<ChannelDomainEventDispatcher>()));
            services.AddSingleton<IDomainEventDispatcher>(provider => provider.GetRequiredService<JammableDispatcher>());
        });
        var owner = await OwnerAsync(factory, ct);
        var taskId = await LinkedTaskAsync(owner, ct);
        var jam = factory.Services.GetRequiredService<JammableDispatcher>();

        jam.Jammed = true;
        try
        {
            using var scope = factory.Services.CreateScope();
            var completed = new TaskCompleted(taskId, owner.User, DateTimeOffset.UtcNow, "Pay rent", owner.ListId, null) { On = UtcToday };
            var accrual = scope.ServiceProvider.GetServices<IDomainEventHandler>().OfType<FixedCostAccrual>().Single();

            await accrual.HandleAsync(new DomainEventEnvelope(1, completed), ct).WaitAsync(TimeSpan.FromSeconds(5), ct);

            var entries = scope.ServiceProvider.GetRequiredService<IDocumentStore<MoneyEntry>>();
            var entryId = FixedCost.EntryIdFor(FixedCost.IdFor(taskId), null);
            await StatisticsFeed.EventuallyAsync(() => entries.LoadAsync(entryId, ct), entry => entry is not null, ct);
        }
        finally
        {
            jam.Jammed = false;
        }
    }

    sealed class JammableDispatcher(ChannelDomainEventDispatcher inner) : IDomainEventDispatcher
    {
        public volatile bool Jammed;

        public async Task PublishAsync(IReadOnlyList<DomainEventEnvelope> events, CancellationToken ct)
        {
            while (Jammed)
            {
                await Task.Delay(50, ct);
            }

            await inner.PublishAsync(events, ct);
        }
    }

    [Fact]
    public async Task UntickAndTickAgainRecordsNothingMore()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        await using var factory = new ApiFactory(fixture);
        var owner = await OwnerAsync(factory, ct);
        var taskId = await LinkedTaskAsync(owner, ct);
        await SendAsync(owner.Client, ct, new CompleteTask(Guid.NewGuid(), owner.User, taskId, UtcToday));
        await EventuallyAccruedAsync(owner.Client, entries => entries.Count > 0, ct);

        await SendAsync(owner.Client, ct,
            new ReopenTask(Guid.NewGuid(), owner.User, taskId),
            new CompleteTask(Guid.NewGuid(), owner.User, taskId, UtcToday));

        var entry = Assert.Single(await AfterASentinelAsync(owner, ct));
        Assert.Equal(FixedCost.IdFor(taskId), CostOf(entry));
    }

    [Fact]
    public async Task AListMemberWithoutBudgetAccessStillRecords()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        await using var factory = new ApiFactory(fixture);
        var owner = await OwnerAsync(factory, ct);
        var token = Sharing.FreshToken();
        var sharedList = await Sharing.SharedListAsync(owner.Client, owner.User, ct, token: token);
        var member = factory.ClientFor(Guid.NewGuid().ToString());
        var memberId = await SignInAsync(member, ct);
        (await Sharing.JoinAsync(member, ct, token)).EnsureSuccessStatusCode();
        var taskId = await LinkedTaskAsync(owner, ct, listId: sharedList);

        await SendAsync(member, ct, new CompleteTask(Guid.NewGuid(), memberId, taskId, UtcToday));

        var entry = Assert.Single(await EventuallyAccruedAsync(owner.Client, entries => entries.Count > 0, ct));
        Assert.Equal(FixedCost.IdFor(taskId), CostOf(entry));
        Assert.Empty(await AccruedAsync(member, ct));
    }

    [Fact]
    public async Task ACompletionBeforeTheLinkRecordsNothing()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        await using var factory = new ApiFactory(fixture);
        var owner = await OwnerAsync(factory, ct);
        var taskId = Guid.NewGuid();
        await SendAsync(owner.Client, ct,
            new CreateTask(Guid.NewGuid(), owner.User, taskId, owner.ListId, "Pay rent"),
            new CompleteTask(Guid.NewGuid(), owner.User, taskId, UtcToday));
        await SendAsync(owner.Client, ct,
            new CreateFixedCost(Guid.NewGuid(), owner.User, owner.BudgetId, taskId, CategoryKind.Expense, "Rent", "Housing", 100m));

        using (var scope = factory.Services.CreateScope())
        {
            var task = (await scope.ServiceProvider.GetRequiredService<IDocumentStore<TodoTask>>().LoadAsync(taskId, ct))!;
            var completed = new TaskCompleted(taskId, owner.User, task.CompletedAt!.Value, task.Name, task.ListId, null) { On = UtcToday };
            var accrual = scope.ServiceProvider.GetServices<IDomainEventHandler>().OfType<FixedCostAccrual>().Single();
            await accrual.HandleAsync(new DomainEventEnvelope(1, completed), ct);
        }

        Assert.Empty(await AfterASentinelAsync(owner, ct));
    }

    [Fact]
    public async Task AnUnlinkedTaskRecordsNothing()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        await using var factory = new ApiFactory(fixture);
        var owner = await OwnerAsync(factory, ct);
        var taskId = Guid.NewGuid();

        await SendAsync(owner.Client, ct,
            new CreateTask(Guid.NewGuid(), owner.User, taskId, owner.ListId, "Water plants"),
            new CompleteTask(Guid.NewGuid(), owner.User, taskId, UtcToday));

        Assert.Empty(await AfterASentinelAsync(owner, ct));
    }
}
