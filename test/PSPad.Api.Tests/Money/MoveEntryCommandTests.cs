using System.Text.Json;
using PSPad.Api.Tests.Sync;
using PSPad.Module.Money;
using PSPad.Module.Money.Budgets;
using PSPad.Module.Money.Entries;
using PSPad.TestInfrastructure;
using static PSPad.Api.Tests.Commands.Commands;

namespace PSPad.Api.Tests.Budgeting;

[IntegrationTest]
[Collection(MongoCollection.Name)]
public class MoveEntryCommandTests(MongoFixture fixture)
{
    static readonly DateOnly Day = new(2026, 10, 9);

    static Money Eur(decimal amount) => new(amount, "EUR", 4.25m, Day);

    static JsonElement Entry(IReadOnlyList<JsonElement> entries, Guid id) =>
        Assert.Single(entries, entry => entry.GetProperty("id").GetGuid() == id);

    async Task<(HttpClient Client, Guid User)> SignedInAsync(ApiFactory factory, CancellationToken ct, string name = "Owner")
    {
        var client = factory.ClientFor(Guid.NewGuid().ToString());
        client.DefaultRequestHeaders.Add("X-Test-Name", name);
        return (client, await SignInAsync(client, ct));
    }

    [Fact]
    public async Task AMovedEntryLeavesItsBudgetAndArrivesWholeInTheOther()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        await using var factory = new ApiFactory(fixture);
        var (owner, ownerId) = await SignedInAsync(factory, ct);
        var household = Guid.NewGuid();
        var holiday = Guid.NewGuid();
        var entryId = Guid.NewGuid();
        var newId = Guid.NewGuid();
        await SendAsync(owner, ct,
            new CreateBudget(Guid.NewGuid(), ownerId, household, "Household"),
            new CreateBudget(Guid.NewGuid(), ownerId, holiday, "Holiday"),
            new RecordExpense(Guid.NewGuid(), ownerId, entryId, household, "Sunscreen", "Diving", Eur(12.5m), Day, "beach"));

        await SendAsync(owner, ct, new MoveEntry(Guid.NewGuid(), ownerId, entryId, holiday, newId));

        var entries = await SyncedAsync(owner, "moneyentries", ct);
        Assert.True(Entry(entries, entryId).GetProperty("deleted").GetBoolean());
        var moved = Entry(entries, newId);
        Assert.False(moved.GetProperty("deleted").GetBoolean());
        Assert.Equal(holiday, moved.GetProperty("budgetId").GetGuid());
        Assert.Equal("Sunscreen", moved.GetProperty("name").GetString());
        Assert.Equal("Diving", moved.GetProperty("category").GetString());
        Assert.Equal("beach", moved.GetProperty("note").GetString());
        Assert.Equal(4.25m, moved.GetProperty("money").GetProperty("rateToPln").GetDecimal());
        var holidayBudget = Assert.Single(await SyncedAsync(owner, "budgets", ct), budget => budget.GetProperty("id").GetGuid() == holiday);
        Assert.Contains("Diving", holidayBudget.GetProperty("_expenseCategories").EnumerateArray().Select(name => name.GetString()));
    }

    [Fact]
    public async Task MembersOfEachBudgetSeeTheirSideOfTheMove()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        await using var factory = new ApiFactory(fixture);
        var (owner, ownerId) = await SignedInAsync(factory, ct);
        var (anna, _) = await SignedInAsync(factory, ct, "Anna");
        var (ben, _) = await SignedInAsync(factory, ct, "Ben");
        var annaToken = Sharing.FreshToken();
        var benToken = Sharing.FreshToken();
        var household = await BudgetSharing.SharedBudgetAsync(owner, ownerId, ct, annaToken);
        var holiday = await BudgetSharing.SharedBudgetAsync(owner, ownerId, ct, benToken);
        (await BudgetSharing.JoinAsync(anna, ct, annaToken)).EnsureSuccessStatusCode();
        (await BudgetSharing.JoinAsync(ben, ct, benToken)).EnsureSuccessStatusCode();
        var entryId = Guid.NewGuid();
        var newId = Guid.NewGuid();
        await SendAsync(owner, ct,
            new RecordExpense(Guid.NewGuid(), ownerId, entryId, household, "Sunscreen", "Food", Eur(12.5m), Day, null));
        Assert.False(Entry(await SyncedAsync(anna, "moneyentries", ct), entryId).GetProperty("deleted").GetBoolean());

        await SendAsync(owner, ct, new MoveEntry(Guid.NewGuid(), ownerId, entryId, holiday, newId));

        var annaSees = await SyncedAsync(anna, "moneyentries", ct);
        Assert.True(Entry(annaSees, entryId).GetProperty("deleted").GetBoolean());
        Assert.DoesNotContain(annaSees, entry => entry.GetProperty("id").GetGuid() == newId);
        var benSees = await SyncedAsync(ben, "moneyentries", ct);
        Assert.Equal(holiday, Entry(benSees, newId).GetProperty("budgetId").GetGuid());
        Assert.DoesNotContain(benSees, entry => entry.GetProperty("id").GetGuid() == entryId);
    }

    [Fact]
    public async Task APurchaseWithReturnsIsRefusedAndNothingChanges()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        await using var factory = new ApiFactory(fixture);
        var (owner, ownerId) = await SignedInAsync(factory, ct);
        var household = Guid.NewGuid();
        var holiday = Guid.NewGuid();
        var purchaseId = Guid.NewGuid();
        await SendAsync(owner, ct,
            new CreateBudget(Guid.NewGuid(), ownerId, household, "Household"),
            new CreateBudget(Guid.NewGuid(), ownerId, holiday, "Holiday"),
            new RecordExpense(Guid.NewGuid(), ownerId, purchaseId, household, "Kettle", "Home", Eur(40m), Day, null),
            new RecordReturn(Guid.NewGuid(), ownerId, Guid.NewGuid(), purchaseId, 10m, Day, null));

        var result = Assert.Single(await TrySendAsync(owner, ct, new MoveEntry(Guid.NewGuid(), ownerId, purchaseId, holiday, Guid.NewGuid())));

        Assert.False(result.Accepted);
        Assert.Equal("A purchase with returns can't move to another budget.", result.Rejection);
        var purchase = Entry(await SyncedAsync(owner, "moneyentries", ct), purchaseId);
        Assert.False(purchase.GetProperty("deleted").GetBoolean());
        Assert.Equal(household, purchase.GetProperty("budgetId").GetGuid());
    }
}
