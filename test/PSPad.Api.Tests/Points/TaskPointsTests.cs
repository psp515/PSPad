using System.Net.Http.Json;
using System.Text.Json;
using MongoDB.Driver;
using PSPad.Api.Tests.Sync;
using PSPad.Contracts;
using PSPad.Module.Tasks.Areas;
using PSPad.Module.Tasks.Lists;
using PSPad.Module.Tasks.Points;
using PSPad.Module.Tasks.Recurrence;
using PSPad.Module.Tasks.Tasks;
using PSPad.TestInfrastructure;

namespace PSPad.Api.Tests.Points;

[IntegrationTest]
[Collection(MongoCollection.Name)]
public class TaskPointsTests(MongoFixture fixture)
{
    static DateOnly UtcToday => PointsClock.Today;

    [Fact]
    public async Task CompletingALinkedTaskRecordsItsPointsOnceAcrossReopening()
    {
        await using var factory = PointsClock.Factory(fixture);
        var client = factory.ClientFor(Guid.NewGuid().ToString());
        var user = (await client.GetFromJsonAsync<MeResponse>("/api/me", TestContext.Current.CancellationToken))!.UserId;
        var taskId = await SeedTask(client, user);
        await Send(client, new LinkTaskPoints(Guid.NewGuid(), user, taskId, 20));

        await Send(client, new CompleteTask(Guid.NewGuid(), user, taskId, UtcToday));
        var entry = Assert.Single(await EntriesFor(taskId));
        Assert.Equal(20, entry.Points);
        Assert.Equal(PointEntryKind.Task, entry.Kind);
        Assert.Equal(UtcToday, entry.Day);

        await Send(client, new ReopenTask(Guid.NewGuid(), user, taskId));
        await Send(client, new CompleteTask(Guid.NewGuid(), user, taskId, UtcToday));
        Assert.Single(await EntriesFor(taskId));
    }

    [Fact]
    public async Task ACompletionWithoutALinkRecordsNothing()
    {
        await using var factory = PointsClock.Factory(fixture);
        var client = factory.ClientFor(Guid.NewGuid().ToString());
        var user = (await client.GetFromJsonAsync<MeResponse>("/api/me", TestContext.Current.CancellationToken))!.UserId;
        var taskId = await SeedTask(client, user);

        await Send(client, new CompleteTask(Guid.NewGuid(), user, taskId, UtcToday));

        Assert.Empty(await EntriesFor(taskId));
    }

    [Fact]
    public async Task TickingALinkedRecurringTaskRecordsItsPointsOncePerDay()
    {
        await using var factory = PointsClock.Factory(fixture);
        var client = factory.ClientFor(Guid.NewGuid().ToString());
        var user = (await client.GetFromJsonAsync<MeResponse>("/api/me", TestContext.Current.CancellationToken))!.UserId;
        var taskId = await SeedTask(client, user);
        await Send(client, new SetTaskRecurrence(Guid.NewGuid(), user, taskId, RecurrenceRule.Daily(UtcToday)));
        await Send(client, new LinkTaskPoints(Guid.NewGuid(), user, taskId, 5));

        await Send(client, new CompleteOccurrence(Guid.NewGuid(), user, taskId, UtcToday, true));
        await Send(client, new CompleteOccurrence(Guid.NewGuid(), user, taskId, UtcToday, false));
        await Send(client, new CompleteOccurrence(Guid.NewGuid(), user, taskId, UtcToday, true));

        var entry = Assert.Single(await EntriesFor(taskId));
        Assert.Equal(5, entry.Points);
        Assert.Equal(UtcToday, entry.Day);
    }

    [Fact]
    public async Task TheClientsDayWinsOverTheServersClock()
    {
        await using var factory = PointsClock.Factory(fixture);
        var client = factory.ClientFor(Guid.NewGuid().ToString());
        var user = (await client.GetFromJsonAsync<MeResponse>("/api/me", TestContext.Current.CancellationToken))!.UserId;
        var taskId = await SeedTask(client, user);
        await Send(client, new LinkTaskPoints(Guid.NewGuid(), user, taskId, 8));

        await Send(client, new CompleteTask(Guid.NewGuid(), user, taskId, UtcToday.AddDays(-1)));

        Assert.Equal(UtcToday.AddDays(-1), Assert.Single(await EntriesFor(taskId)).Day);
    }

    [Fact]
    public async Task WithoutAClientDayTheServersUtcDateIsUsed()
    {
        await using var factory = PointsClock.Factory(fixture);
        var client = factory.ClientFor(Guid.NewGuid().ToString());
        var user = (await client.GetFromJsonAsync<MeResponse>("/api/me", TestContext.Current.CancellationToken))!.UserId;
        var taskId = await SeedTask(client, user);
        await Send(client, new LinkTaskPoints(Guid.NewGuid(), user, taskId, 8));

        await Send(client, new CompleteTask(Guid.NewGuid(), user, taskId));

        Assert.Equal(UtcToday, Assert.Single(await EntriesFor(taskId)).Day);
    }

    [Fact]
    public async Task AClientDayOutsideTheWindowFallsBackToTheUtcDate()
    {
        await using var factory = PointsClock.Factory(fixture);
        var client = factory.ClientFor(Guid.NewGuid().ToString());
        var user = (await client.GetFromJsonAsync<MeResponse>("/api/me", TestContext.Current.CancellationToken))!.UserId;
        var taskId = await SeedTask(client, user);
        await Send(client, new LinkTaskPoints(Guid.NewGuid(), user, taskId, 8));

        await Send(client, new CompleteTask(Guid.NewGuid(), user, taskId, UtcToday.AddDays(-90)));

        Assert.Equal(UtcToday, Assert.Single(await EntriesFor(taskId)).Day);
    }

    [Fact]
    public async Task EachMemberOfASharedListRecordsOnlyTheirOwnLinkedValue()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var factory = PointsClock.Factory(fixture);
        var owner = factory.ClientFor(Guid.NewGuid().ToString());
        var ownerId = await Sharing.SignInAsync(owner, ct);
        var member = factory.ClientFor(Guid.NewGuid().ToString());
        var memberId = await Sharing.SignInAsync(member, ct);
        var bystander = factory.ClientFor(Guid.NewGuid().ToString());
        var bystanderId = await Sharing.SignInAsync(bystander, ct);
        var token = Sharing.FreshToken();
        var listId = await Sharing.SharedListAsync(owner, ownerId, ct, token: token);
        (await Sharing.JoinAsync(member, ct, token)).EnsureSuccessStatusCode();
        (await Sharing.JoinAsync(bystander, ct, token)).EnsureSuccessStatusCode();
        var taskId = Guid.NewGuid();
        await Send(owner, new CreateTask(Guid.NewGuid(), ownerId, taskId, listId, "Vacuum"));
        await Send(owner, new LinkTaskPoints(Guid.NewGuid(), ownerId, taskId, 20));
        await Send(member, new LinkTaskPoints(Guid.NewGuid(), memberId, taskId, 7));

        await Send(member, new CompleteTask(Guid.NewGuid(), memberId, taskId, UtcToday));
        var first = Assert.Single(await EntriesFor(taskId));
        Assert.Equal(memberId, first.UserId);
        Assert.Equal(7, first.Points);

        await Send(member, new ReopenTask(Guid.NewGuid(), memberId, taskId));
        await Send(owner, new CompleteTask(Guid.NewGuid(), ownerId, taskId, UtcToday));
        var entries = await EntriesFor(taskId);
        Assert.Equal(2, entries.Count);
        Assert.Equal(20, Assert.Single(entries, entry => entry.UserId == ownerId).Points);
        Assert.Equal(7, Assert.Single(entries, entry => entry.UserId == memberId).Points);

        await Send(owner, new ReopenTask(Guid.NewGuid(), ownerId, taskId));
        await Send(bystander, new CompleteTask(Guid.NewGuid(), bystanderId, taskId, UtcToday));
        Assert.DoesNotContain(await EntriesFor(taskId), entry => entry.UserId == bystanderId);
    }

    async Task<List<PointEntry>> EntriesFor(Guid taskId) =>
        await Persistence.TestContext.For(fixture).Collection<PointEntry>()
            .Find(Builders<PointEntry>.Filter.Eq(entry => entry.TaskId, taskId))
            .ToListAsync(TestContext.Current.CancellationToken);

    static async Task<Guid> SeedTask(HttpClient client, Guid user)
    {
        var areaId = Guid.NewGuid();
        var listId = Guid.NewGuid();
        var taskId = Guid.NewGuid();
        await Send(client,
            new CreateArea(Guid.NewGuid(), user, areaId, "Home", 0),
            new CreateTaskList(Guid.NewGuid(), user, listId, areaId, "Chores", 0),
            new CreateTask(Guid.NewGuid(), user, taskId, listId, "Vacuum"));
        return taskId;
    }

    static async Task Send(HttpClient client, params object[] commands)
    {
        var ct = TestContext.Current.CancellationToken;
        var envelopes = commands
            .Select(command => new CommandEnvelope(
                command.GetType().Name, JsonSerializer.SerializeToElement(command, command.GetType())))
            .ToArray();
        var response = await client.PostAsJsonAsync("/api/commands", envelopes, ct);
        response.EnsureSuccessStatusCode();
        foreach (var result in (await response.Content.ReadFromJsonAsync<CommandResponse[]>(ct))!)
        {
            Assert.True(result.Accepted, result.ToString());
        }
    }
}
