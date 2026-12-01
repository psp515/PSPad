using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;
using PSPad.Api.Points;
using PSPad.Api.Tests.Identity;
using PSPad.Contracts;
using PSPad.Module.Tasks.Points;
using PSPad.TestInfrastructure;

namespace PSPad.Api.Tests.Points;

[IntegrationTest]
[Collection(MongoCollection.Name)]
public class PointsSyncTests(MongoFixture fixture)
{
    static CancellationToken Ct => global::Xunit.TestContext.Current.CancellationToken;

    static DateOnly UtcToday => DateOnly.FromDateTime(DateTime.UtcNow.Date);

    [Fact]
    public async Task HabitsEntriesAndTheBoardSyncToTheirOwner()
    {
        await using var factory = new ApiFactory(fixture);
        var client = factory.ClientFor(Guid.NewGuid().ToString());
        var user = (await client.GetFromJsonAsync<MeResponse>("/api/me", Ct))!.UserId;
        var habitId = Guid.NewGuid();
        var taskId = await PointsHttp.SeedTask(client, user);

        await PointsHttp.Send(client,
            new CreateHabit(Guid.NewGuid(), user, habitId, "Stretch", 3, true),
            new LogHabit(Guid.NewGuid(), user, Guid.NewGuid(), habitId, UtcToday),
            new LinkTaskPoints(Guid.NewGuid(), user, taskId, 20));

        var sync = (await client.GetFromJsonAsync<SyncResponse>("/api/sync?since=0", Ct))!;

        Assert.Single(sync.Documents["habits"]);
        Assert.Single(sync.Documents["pointentries"]);
        Assert.Single(sync.Documents["pointsboards"]);
        Assert.Empty(sync.Documents["pointsdays"]);
    }

    [Fact]
    public async Task AnotherUsersPointsDoNotSync()
    {
        await using var factory = new ApiFactory(fixture);
        var owner = factory.ClientFor(Guid.NewGuid().ToString());
        var ownerId = (await owner.GetFromJsonAsync<MeResponse>("/api/me", Ct))!.UserId;
        var other = factory.ClientFor(Guid.NewGuid().ToString());
        await other.GetFromJsonAsync<MeResponse>("/api/me", Ct);
        await PointsHttp.Send(owner, new CreateHabit(Guid.NewGuid(), ownerId, Guid.NewGuid(), "Stretch", 3, true));

        var sync = (await other.GetFromJsonAsync<SyncResponse>("/api/sync?since=0", Ct))!;

        Assert.Empty(sync.Documents["habits"]);
    }

    [Fact]
    public async Task ClosingADayIsRefusedFromAClient()
    {
        await using var factory = new ApiFactory(fixture);
        var client = factory.ClientFor(Guid.NewGuid().ToString());
        var user = (await client.GetFromJsonAsync<MeResponse>("/api/me", Ct))!.UserId;
        var command = new ClosePointsDay(Guid.NewGuid(), user, UtcToday.AddDays(-1));

        var response = await client.PostAsJsonAsync("/api/commands",
            new[] { new CommandEnvelope(nameof(ClosePointsDay), JsonSerializer.SerializeToElement(command)) }, Ct);
        response.EnsureSuccessStatusCode();
        var result = Assert.Single((await response.Content.ReadFromJsonAsync<CommandResponse[]>(Ct))!);

        Assert.False(result.Accepted);
        Assert.True(result.Unrecoverable);
    }

    [Fact]
    public async Task DeletingTheAccountRemovesTheClosingProgress()
    {
        var keycloak = new FakeKeycloakAdminClient(succeeds: true);
        await using var factory = new ApiFactory(fixture, keycloak);
        var client = factory.ClientFor(Guid.NewGuid().ToString());
        var user = (await client.GetFromJsonAsync<MeResponse>("/api/me", Ct))!.UserId;
        await PointsHttp.Send(client, new RecordBehaviour(Guid.NewGuid(), user, Guid.NewGuid(), 5, UtcToday.AddDays(-1), "x"));
        using (var scope = factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<PointsDayCloser>().RunAsync(DateTimeOffset.UtcNow, Ct);
        }

        var context = Persistence.TestContext.For(fixture);
        var progress = context.Collection<BsonDocument>("pointsprogress");
        Assert.Equal(1, await progress.CountDocumentsAsync(Builders<BsonDocument>.Filter.Eq("userId", user), cancellationToken: Ct));

        (await client.DeleteAsync("/api/account", Ct)).EnsureSuccessStatusCode();

        Assert.Equal(0, await progress.CountDocumentsAsync(Builders<BsonDocument>.Filter.Eq("userId", user), cancellationToken: Ct));
    }
}
