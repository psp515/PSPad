using PSPad.Api.Tests.Sync;
using PSPad.Module.Money.Budgets;
using PSPad.Module.Money.FixedCosts;
using PSPad.TestInfrastructure;
using static PSPad.Api.Tests.Commands.Commands;

namespace PSPad.Api.Tests.Budgeting;

[IntegrationTest]
[Collection(MongoCollection.Name)]
public class FixedCostCommandTests(MongoFixture fixture)
{
    [Fact]
    public async Task ACreatedFixedCostSyncsToItsOwner()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        await using var factory = new ApiFactory(fixture);
        var client = factory.ClientFor(Guid.NewGuid().ToString());
        var user = await SignInAsync(client, ct);
        var budgetId = Guid.NewGuid();
        var taskId = Guid.NewGuid();
        await SendAsync(client, ct,
            new CreateBudget(Guid.NewGuid(), user, budgetId, "Personal"),
            new CreateFixedCost(Guid.NewGuid(), user, budgetId, taskId, CategoryKind.Expense, "Rent", "Housing", 2600.10m));

        var row = Assert.Single(await SyncedAsync(client, "fixedcosts", ct));

        Assert.Equal(FixedCost.IdFor(taskId), row.GetProperty("id").GetGuid());
        Assert.Equal(user, row.GetProperty("userId").GetGuid());
        Assert.Equal(budgetId, row.GetProperty("budgetId").GetGuid());
        Assert.Equal(taskId, row.GetProperty("taskId").GetGuid());
        Assert.Equal("Rent", row.GetProperty("name").GetString());
        Assert.Equal("Housing", row.GetProperty("category").GetString());
        Assert.Equal(2600.10m, row.GetProperty("amount").GetDecimal());
        Assert.True(row.TryGetProperty("linkedAt", out _));
    }

    [Fact]
    public async Task AMemberOfTheBudgetPullsItsFixedCosts()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        await using var factory = new ApiFactory(fixture);
        var owner = factory.ClientFor(Guid.NewGuid().ToString());
        var ownerId = await SignInAsync(owner, ct);
        var member = factory.ClientFor(Guid.NewGuid().ToString());
        await SignInAsync(member, ct);
        var token = Guid.NewGuid().ToString("N");
        var budgetId = await BudgetSharing.SharedBudgetAsync(owner, ownerId, ct, token);
        (await BudgetSharing.JoinAsync(member, ct, token)).EnsureSuccessStatusCode();
        var taskId = Guid.NewGuid();
        await SendAsync(owner, ct,
            new CreateFixedCost(Guid.NewGuid(), ownerId, budgetId, taskId, CategoryKind.Expense, "Rent", "Housing", 2600.10m));

        var row = Assert.Single(await SyncedAsync(member, "fixedcosts", ct));

        Assert.Equal(FixedCost.IdFor(taskId), row.GetProperty("id").GetGuid());
        Assert.Equal(2600.10m, row.GetProperty("amount").GetDecimal());
    }

    [Fact]
    public async Task ASecondFixedCostForTheSameTaskIsRejected()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        await using var factory = new ApiFactory(fixture);
        var client = factory.ClientFor(Guid.NewGuid().ToString());
        var user = await SignInAsync(client, ct);
        var budgetId = Guid.NewGuid();
        var taskId = Guid.NewGuid();
        await SendAsync(client, ct,
            new CreateBudget(Guid.NewGuid(), user, budgetId, "Personal"),
            new CreateFixedCost(Guid.NewGuid(), user, budgetId, taskId, CategoryKind.Expense, "Rent", "Housing", 100m));

        var result = Assert.Single(await TrySendAsync(client, ct,
            new CreateFixedCost(Guid.NewGuid(), user, budgetId, taskId, CategoryKind.Expense, "Rent again", "Housing", 50m)));

        Assert.False(result.Accepted);
        Assert.Equal("That task already pays a fixed cost.", result.Rejection);
        Assert.True(result.Unrecoverable);
    }

    [Fact]
    public async Task AnAccrueSentFromAClientIsRefused()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        await using var factory = new ApiFactory(fixture);
        var client = factory.ClientFor(Guid.NewGuid().ToString());
        var user = await SignInAsync(client, ct);

        var result = Assert.Single(await TrySendAsync(client, ct,
            new AccrueFixedCost(Guid.NewGuid(), user, Guid.NewGuid(), null, new DateOnly(2026, 10, 9))));

        Assert.False(result.Accepted);
        Assert.Equal("AccrueFixedCost cannot be sent from a client.", result.Rejection);
    }
}
