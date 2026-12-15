using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MongoDB.Bson;
using MongoDB.Driver;
using PSPad.Api.Tests.Identity;
using PSPad.Api.Tests.Persistence;
using PSPad.Api.Tests.Sync;
using PSPad.Contracts;
using PSPad.Infrastructure.Mongo;
using PSPad.Module.Investments.Accounts;
using PSPad.Module.Investments.Instruments;
using PSPad.Module.Investments.Operations;
using PSPad.Module.Money;
using PSPad.Module.Money.Balance;
using PSPad.Module.Money.Budgets;
using PSPad.Module.Money.Entries;
using PSPad.Module.Money.FixedCosts;
using PSPad.Module.Money.Preferences;
using PSPad.Module.Money.Values;
using PSPad.Module.Presentation.UserViews;
using PSPad.Module.Presentation.AreaViews;
using PSPad.Module.Tasks.Areas;
using PSPad.Module.Tasks.Lists;
using PSPad.TestInfrastructure;

namespace PSPad.Api.Tests.Endpoints;

[IntegrationTest]
[Collection(MongoCollection.Name)]
public class AccountEndpointTests(MongoFixture fixture)
{
    [Fact]
    public async Task DeletingTheAccountRemovesEveryDocumentForThatUser()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        var subject = Guid.NewGuid().ToString();
        var keycloak = new FakeKeycloakAdminClient(succeeds: true);
        await using var factory = new ApiFactory(fixture, keycloak);
        var client = factory.ClientFor(subject);
        var me = await client.GetFromJsonAsync<MeResponse>("/api/me", ct);
        var userId = me!.UserId;

        await client.PostAsJsonAsync("/api/commands", new[]
        {
            new CommandEnvelope(
                nameof(CreateArea),
                JsonSerializer.SerializeToElement(new CreateArea(Guid.NewGuid(), userId, Guid.NewGuid(), "Home", 0)))
        }, ct);

        var response = await client.DeleteAsync("/api/account", ct);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<DeleteAccountResponse>(ct);

        Assert.True(result!.KeycloakRemoved);
        Assert.Equal([subject], keycloak.DeletedSubjects);

        var context = Persistence.TestContext.For(fixture);
        var collectionNames = await (await context.Database.ListCollectionNamesAsync(cancellationToken: ct))
            .ToListAsync(ct);

        foreach (var name in collectionNames)
        {
            var remaining = await context.Collection<BsonDocument>(name)
                .Find(Builders<BsonDocument>.Filter.Eq("userId", userId))
                .CountDocumentsAsync(ct);

            Assert.True(remaining == 0, $"Collection '{name}' still has {remaining} document(s) for the deleted user.");
        }
    }

    [Fact]
    public async Task DeletingTheAccountRemovesItsAreaViews()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        await using var factory = new ApiFactory(fixture, new FakeKeycloakAdminClient(succeeds: true));
        var client = factory.ClientFor(Guid.NewGuid().ToString());
        var userId = (await client.GetFromJsonAsync<MeResponse>("/api/me", ct))!.UserId;
        var list = Guid.NewGuid();
        var area = new CreateArea(Guid.NewGuid(), userId, Guid.NewGuid(), "Dom", 0);
        var reorder = new ReorderLists(Guid.NewGuid(), userId, area.AreaId, [list], list, 0);

        await client.PostAsJsonAsync("/api/commands", new[]
        {
            new CommandEnvelope(nameof(CreateArea), JsonSerializer.SerializeToElement(area)),
            new CommandEnvelope(nameof(ReorderLists), JsonSerializer.SerializeToElement(reorder)),
            new CommandEnvelope(nameof(ShowFinishedOnSchedule),
                JsonSerializer.SerializeToElement(new ShowFinishedOnSchedule(Guid.NewGuid(), userId, true)))
        }, ct);

        var context = Persistence.TestContext.For(fixture);
        var userFilter = Builders<BsonDocument>.Filter.Eq("userId", userId);
        var areaViews = context.Collection<BsonDocument>("areaviews");
        var userViews = context.Collection<BsonDocument>("userviews");
        Assert.Equal(1, await areaViews.Find(userFilter).CountDocumentsAsync(ct));
        Assert.Equal(1, await userViews.Find(userFilter).CountDocumentsAsync(ct));

        (await client.DeleteAsync("/api/account", ct)).EnsureSuccessStatusCode();

        Assert.Equal(0, await areaViews.Find(userFilter).CountDocumentsAsync(ct));
        Assert.Equal(0, await userViews.Find(userFilter).CountDocumentsAsync(ct));
    }

    [Fact]
    public async Task DeletingTheAccountRemovesItsMoneyAndInvestmentDocuments()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        await using var factory = new ApiFactory(fixture, new FakeKeycloakAdminClient(succeeds: true));
        var client = factory.ClientFor(Guid.NewGuid().ToString());
        var userId = await Sharing.SignInAsync(client, ct);
        var budgetId = Guid.NewGuid();
        var day = new DateOnly(2026, 10, 9);
        var investmentAccountId = Guid.NewGuid();

        await Sharing.SendAsync(client, ct,
            new CreateBudget(Guid.NewGuid(), userId, budgetId, "Personal"),
            new SetDefaultCurrency(Guid.NewGuid(), userId, "EUR"),
            new RecordExpense(Guid.NewGuid(), userId, Guid.NewGuid(), budgetId, "Rolls", "Food",
                new Money(3m, "PLN", 1m, day), day, null),
            new StartBalanceMonth(Guid.NewGuid(), userId, budgetId, new YearMonth(2026, 10)),
            new CreateFixedCost(Guid.NewGuid(), userId, budgetId, Guid.NewGuid(),
                CategoryKind.Expense, "Rent", "Housing", 100m),
            new CreateInvestmentAccount(Guid.NewGuid(), userId, investmentAccountId, "IKE", "PLN", Broker.Xtb, null),
            new EnsureInstrument(Guid.NewGuid(), userId, "PQR.PL", "Pqr SA"),
            new RecordInvestmentOperation(Guid.NewGuid(), userId, Guid.NewGuid(), investmentAccountId,
                OperationKind.Deposit, new DateTimeOffset(day, TimeOnly.MinValue, TimeSpan.Zero), null, null, null,
                new Money(500m, "PLN", 1m, day), null, OperationSource.Manual, null, null));

        var context = Persistence.TestContext.For(fixture);
        var owned = Builders<BsonDocument>.Filter.Eq("userId", userId);
        string[] collections =
        [
            "budgets", "moneypreferences", "moneyentries", "balancesnapshots", "fixedcosts",
            "investmentportfolios", "investmentaccounts", "investmentoperations", "instruments"
        ];
        foreach (var name in collections)
        {
            Assert.Equal(1, await context.Collection<BsonDocument>(name).Find(owned).CountDocumentsAsync(ct));
        }

        (await client.DeleteAsync("/api/account", ct)).EnsureSuccessStatusCode();

        foreach (var name in collections)
        {
            Assert.Equal(0, await context.Collection<BsonDocument>(name).Find(owned).CountDocumentsAsync(ct));
        }
    }

    [Fact]
    public async Task AKeycloakFailureStillReportsSuccessBecauseTheDataIsAlreadyGone()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        var subject = Guid.NewGuid().ToString();
        var keycloak = new FakeKeycloakAdminClient(succeeds: false);
        await using var factory = new ApiFactory(fixture, keycloak);
        var client = factory.ClientFor(subject);
        var me = await client.GetFromJsonAsync<MeResponse>("/api/me", ct);
        var userId = me!.UserId;

        var response = await client.DeleteAsync("/api/account", ct);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<DeleteAccountResponse>(ct);
        Assert.False(result!.KeycloakRemoved);

        var context = Persistence.TestContext.For(fixture);
        var remainingUsers = await context.Collection<BsonDocument>("users")
            .Find(Builders<BsonDocument>.Filter.Eq("userId", userId))
            .CountDocumentsAsync(ct);
        Assert.Equal(0, remainingUsers);
    }

    [Fact]
    public async Task DeletingOneUsersAccountNeverTouchesAnotherUsersData()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        var subjectA = Guid.NewGuid().ToString();
        var subjectB = Guid.NewGuid().ToString();
        var keycloak = new FakeKeycloakAdminClient(succeeds: true);
        await using var factory = new ApiFactory(fixture, keycloak);

        var clientA = factory.ClientFor(subjectA);
        var meA = await clientA.GetFromJsonAsync<MeResponse>("/api/me", ct);
        var userIdA = meA!.UserId;

        var clientB = factory.ClientFor(subjectB);
        var meB = await clientB.GetFromJsonAsync<MeResponse>("/api/me", ct);
        var userIdB = meB!.UserId;

        await clientA.PostAsJsonAsync("/api/commands", new[]
        {
            new CommandEnvelope(
                nameof(CreateArea),
                JsonSerializer.SerializeToElement(new CreateArea(Guid.NewGuid(), userIdA, Guid.NewGuid(), "A's area", 0)))
        }, ct);

        await clientB.PostAsJsonAsync("/api/commands", new[]
        {
            new CommandEnvelope(
                nameof(CreateArea),
                JsonSerializer.SerializeToElement(new CreateArea(Guid.NewGuid(), userIdB, Guid.NewGuid(), "B's area", 0)))
        }, ct);

        var context = Persistence.TestContext.For(fixture);
        var collectionNames = await (await context.Database.ListCollectionNamesAsync(cancellationToken: ct))
            .ToListAsync(ct);

        var countsForBBeforeDeletion = await CountsPerCollectionAsync(context, collectionNames, userIdB, ct);

        var deleteResponse = await clientA.DeleteAsync("/api/account", ct);
        deleteResponse.EnsureSuccessStatusCode();

        foreach (var name in collectionNames)
        {
            var remainingForA = await context.Collection<BsonDocument>(name)
                .Find(Builders<BsonDocument>.Filter.Eq("userId", userIdA))
                .CountDocumentsAsync(ct);

            Assert.True(remainingForA == 0, $"Collection '{name}' still has {remainingForA} document(s) for the deleted user A.");
        }

        var countsForBAfterDeletion = await CountsPerCollectionAsync(context, collectionNames, userIdB, ct);
        Assert.Equal(countsForBBeforeDeletion, countsForBAfterDeletion);
        Assert.Contains(countsForBAfterDeletion, pair => pair.Value > 0);

        var meBAgain = await clientB.GetFromJsonAsync<MeResponse>("/api/me", ct);
        Assert.Equal(userIdB, meBAgain!.UserId);
    }

    [Fact]
    public async Task AnUnanticipatedKeycloakExceptionStillReturns200WithKeycloakRemovedFalse()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        var subject = Guid.NewGuid().ToString();
        var keycloak = new FakeKeycloakAdminClient(succeeds: true, throws: new InvalidOperationException("boom"));
        await using var factory = new ApiFactory(fixture, keycloak);
        var client = factory.ClientFor(subject);
        await client.GetFromJsonAsync<MeResponse>("/api/me", ct);

        var response = await client.DeleteAsync("/api/account", ct);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<DeleteAccountResponse>(ct);
        Assert.False(result!.KeycloakRemoved);
    }

    [Fact]
    public async Task DeletingTwiceIsHarmless()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        var subject = Guid.NewGuid().ToString();
        var keycloak = new FakeKeycloakAdminClient(succeeds: true);
        await using var factory = new ApiFactory(fixture, keycloak);
        var client = factory.ClientFor(subject);
        await client.GetFromJsonAsync<MeResponse>("/api/me", ct);

        await client.DeleteAsync("/api/account", ct);
        var second = await client.DeleteAsync("/api/account", ct);

        second.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task DeletingAMembersAccountRemovesThemFromSharedLists()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        await using var factory = new ApiFactory(fixture, new FakeKeycloakAdminClient(succeeds: true));
        var owner = factory.ClientFor(Guid.NewGuid().ToString());
        var ownerId = await Sharing.SignInAsync(owner, ct);
        var member = factory.ClientFor(Guid.NewGuid().ToString());
        await Sharing.SignInAsync(member, ct);

        var token = Sharing.FreshToken();
        var listId = await Sharing.SharedListAsync(owner, ownerId, ct, token: token);
        await Sharing.JoinAsync(member, ct, token);

        (await member.DeleteAsync("/api/account", ct)).EnsureSuccessStatusCode();

        var sync = await owner.GetFromJsonAsync<SyncResponse>("/api/sync?since=0", ct);
        var listRow = Assert.Single(sync!.Documents["tasklists"], row => row.GetProperty("id").GetGuid() == listId);
        Assert.Empty(listRow.GetProperty("_members").EnumerateArray());
    }

    [Fact]
    public async Task TheOwnersNextPullSeesTheMembershipChange()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        await using var factory = new ApiFactory(fixture, new FakeKeycloakAdminClient(succeeds: true));
        var owner = factory.ClientFor(Guid.NewGuid().ToString());
        var ownerId = await Sharing.SignInAsync(owner, ct);
        var member = factory.ClientFor(Guid.NewGuid().ToString());
        await Sharing.SignInAsync(member, ct);

        var token = Sharing.FreshToken();
        var listId = await Sharing.SharedListAsync(owner, ownerId, ct, token: token);
        await Sharing.JoinAsync(member, ct, token);

        var afterJoin = await owner.GetFromJsonAsync<SyncResponse>("/api/sync?since=0", ct);

        (await member.DeleteAsync("/api/account", ct)).EnsureSuccessStatusCode();

        var afterDeletion = await owner.GetFromJsonAsync<SyncResponse>($"/api/sync?since={afterJoin!.Marker}", ct);

        var listRow = Assert.Single(
            afterDeletion!.Documents["tasklists"], row => row.GetProperty("id").GetGuid() == listId);
        Assert.Empty(listRow.GetProperty("_members").EnumerateArray());
    }

    [Fact]
    public async Task DeletingAnOwnersAccountLeavesMembersWithNothing()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        await using var factory = new ApiFactory(fixture, new FakeKeycloakAdminClient(succeeds: true));
        var owner = factory.ClientFor(Guid.NewGuid().ToString());
        var ownerId = await Sharing.SignInAsync(owner, ct);
        var member = factory.ClientFor(Guid.NewGuid().ToString());
        await Sharing.SignInAsync(member, ct);

        var token = Sharing.FreshToken();
        await Sharing.SharedListAsync(owner, ownerId, ct, token: token);
        await Sharing.JoinAsync(member, ct, token);

        (await owner.DeleteAsync("/api/account", ct)).EnsureSuccessStatusCode();

        var sync = await member.GetFromJsonAsync<SyncResponse>("/api/sync?since=0", ct);

        Assert.Empty(sync!.Documents["tasklists"]);
        Assert.Empty(sync.MemberListIds ?? []);
    }

    [Fact]
    public async Task DeletingAnAccountRemovesItsSnapshotsAndVisits()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        await using var factory = new ApiFactory(fixture, new FakeKeycloakAdminClient(succeeds: true));
        var owner = factory.ClientFor(Guid.NewGuid().ToString());
        var ownerId = await Sharing.SignInAsync(owner, ct);
        var areaId = Guid.NewGuid();
        var listId = Guid.NewGuid();
        await Sharing.SendAsync(owner, ct,
            new CreateArea(Guid.NewGuid(), ownerId, areaId, "Home", 0),
            new CreateTaskList(Guid.NewGuid(), ownerId, listId, areaId, "Groceries", ListKind.Tasks));

        var publishResponse = await owner.PostAsJsonAsync(
            $"/api/lists/{listId}/snapshots", new PublishSnapshotRequest(DateTimeOffset.UtcNow.AddDays(1)), ct);
        publishResponse.EnsureSuccessStatusCode();
        var published = await publishResponse.Content.ReadFromJsonAsync<PublishedSnapshotView>(ct);

        (await owner.PostAsJsonAsync("/api/me/snapshot-visits", new RecordVisitRequest(published!.Token), ct))
            .EnsureSuccessStatusCode();

        (await owner.DeleteAsync("/api/account", ct)).EnsureSuccessStatusCode();

        var context = Persistence.TestContext.For(fixture);
        Assert.Equal(
            0,
            await context.Collection<BsonDocument>("list_snapshots")
                .Find(Builders<BsonDocument>.Filter.Eq("userId", ownerId))
                .CountDocumentsAsync(ct));
        Assert.Equal(
            0,
            await context.Collection<BsonDocument>("snapshot_visits")
                .Find(Builders<BsonDocument>.Filter.Eq("userId", ownerId))
                .CountDocumentsAsync(ct));
    }

    [Fact]
    public async Task ASignInOlderThanFiveMinutesIsChallengedToStepUpAndNothingIsDeleted()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        var keycloak = new FakeKeycloakAdminClient(succeeds: true);
        await using var factory = new ApiFactory(fixture, keycloak);
        var client = factory.ClientFor(Guid.NewGuid().ToString());
        var userId = (await client.GetFromJsonAsync<MeResponse>("/api/me", ct))!.UserId;
        client.DefaultRequestHeaders.Add("X-Test-Auth-Time", SignedInAgo(TimeSpan.FromMinutes(6)));

        var response = await client.DeleteAsync("/api/account", ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var challenge = Assert.Single(response.Headers.WwwAuthenticate);
        Assert.Equal("Bearer", challenge.Scheme);
        Assert.Contains("error=\"insufficient_user_authentication\"", challenge.Parameter);
        Assert.Contains("max_age=300", challenge.Parameter);
        Assert.Empty(keycloak.DeletedSubjects);
        Assert.Equal(1, await UsersAsync(userId, ct));
    }

    [Fact]
    public async Task TheBrowserClientMayReadTheStepUpChallengeAcrossOrigins()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        await using var factory = new ApiFactory(fixture, new FakeKeycloakAdminClient(succeeds: true));
        var client = factory.ClientFor(Guid.NewGuid().ToString());
        await client.GetFromJsonAsync<MeResponse>("/api/me", ct);
        client.DefaultRequestHeaders.Add("X-Test-Auth-Time", SignedInAgo(TimeSpan.FromHours(1)));
        client.DefaultRequestHeaders.Add("Origin", "http://localhost:5001");

        var response = await client.DeleteAsync("/api/account", ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("WWW-Authenticate",
            response.Headers.GetValues("Access-Control-Expose-Headers"), StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ATokenThatNamesNoSignInTimeIsChallengedToStepUp()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        var keycloak = new FakeKeycloakAdminClient(succeeds: true);
        await using var factory = new ApiFactory(fixture, keycloak);
        var client = factory.ClientFor(Guid.NewGuid().ToString());
        var userId = (await client.GetFromJsonAsync<MeResponse>("/api/me", ct))!.UserId;
        client.DefaultRequestHeaders.Add("X-Test-Auth-Time", "none");

        var response = await client.DeleteAsync("/api/account", ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("insufficient_user_authentication", response.Headers.WwwAuthenticate.Single().Parameter);
        Assert.Empty(keycloak.DeletedSubjects);
        Assert.Equal(1, await UsersAsync(userId, ct));
    }

    [Fact]
    public async Task TheMaximumSignInAgeComesFromConfiguration()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        var keycloak = new FakeKeycloakAdminClient(succeeds: true);
        await using var factory = new ApiFactory(fixture, keycloak, new Dictionary<string, string?>
        {
            ["AccountDeletion:MaxAuthenticationAge"] = "00:30:00"
        });
        var client = factory.ClientFor(Guid.NewGuid().ToString());
        await client.GetFromJsonAsync<MeResponse>("/api/me", ct);
        client.DefaultRequestHeaders.Add("X-Test-Auth-Time", SignedInAgo(TimeSpan.FromMinutes(20)));

        var response = await client.DeleteAsync("/api/account", ct);

        response.EnsureSuccessStatusCode();
        Assert.Single(keycloak.DeletedSubjects);
    }

    static string SignedInAgo(TimeSpan age) =>
        DateTimeOffset.UtcNow.Subtract(age).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);

    async Task<long> UsersAsync(Guid userId, CancellationToken ct) =>
        await Persistence.TestContext.For(fixture).Collection<BsonDocument>("users")
            .Find(Builders<BsonDocument>.Filter.Eq("userId", userId))
            .CountDocumentsAsync(ct);

    static async Task<Dictionary<string, long>> CountsPerCollectionAsync(
        MongoContext context, IReadOnlyList<string> collectionNames, Guid userId, CancellationToken ct)
    {
        var counts = new Dictionary<string, long>();

        foreach (var name in collectionNames)
        {
            counts[name] = await context.Collection<BsonDocument>(name)
                .Find(Builders<BsonDocument>.Filter.Eq("userId", userId))
                .CountDocumentsAsync(ct);
        }

        return counts;
    }
}
