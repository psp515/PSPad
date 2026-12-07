using System.Net.Http.Json;
using PSPad.Module.Tasks.Areas;
using PSPad.Module.Tasks.Lists;
using PSPad.Module.Tasks.Recurrence;
using PSPad.Module.Tasks.Tasks;
using PSPad.Module.Tasks.Today;
using PSPad.TestInfrastructure;
using static PSPad.Api.Tests.Commands.Commands;

namespace PSPad.Api.Tests.Endpoints;

[IntegrationTest]
[Collection(MongoCollection.Name)]
public class SkipOccurrenceTests(MongoFixture fixture)
{
    static DateOnly UtcToday => DateOnly.FromDateTime(DateTime.UtcNow.Date);

    [Fact]
    public async Task ASkippedRepeatLeavesTodayAndComesBackWhenUndone()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        await using var factory = new ApiFactory(fixture);
        var client = factory.ClientFor(Guid.NewGuid().ToString());
        var user = await SignInAsync(client, ct);
        var taskId = await SeedDailyTask(client, user, ct);

        await SendAsync(client, ct, new SkipOccurrence(Guid.NewGuid(), user, taskId, UtcToday, true));
        Assert.Empty((await client.GetFromJsonAsync<TodayEntry[]>("/api/today", ct))!);

        await SendAsync(client, ct, new SkipOccurrence(Guid.NewGuid(), user, taskId, UtcToday, false));
        Assert.Equal(taskId, Assert.Single((await client.GetFromJsonAsync<TodayEntry[]>("/api/today", ct))!).TaskId);
    }

    [Fact]
    public async Task SkippingADoneDayIsRejected()
    {
        var ct = global::Xunit.TestContext.Current.CancellationToken;
        await using var factory = new ApiFactory(fixture);
        var client = factory.ClientFor(Guid.NewGuid().ToString());
        var user = await SignInAsync(client, ct);
        var taskId = await SeedDailyTask(client, user, ct);
        await SendAsync(client, ct, new CompleteOccurrence(Guid.NewGuid(), user, taskId, UtcToday, true));

        var result = Assert.Single(await TrySendAsync(
            client, ct, new SkipOccurrence(Guid.NewGuid(), user, taskId, UtcToday, true)));

        Assert.False(result.Accepted);
        Assert.Equal("That day is already done.", result.Rejection);
    }

    static async Task<Guid> SeedDailyTask(HttpClient client, Guid user, CancellationToken ct)
    {
        var areaId = Guid.NewGuid();
        var listId = Guid.NewGuid();
        var taskId = Guid.NewGuid();
        await SendAsync(client, ct,
            new CreateArea(Guid.NewGuid(), user, areaId, "Home", 0),
            new CreateTaskList(Guid.NewGuid(), user, listId, areaId, "Habits"),
            new CreateTask(Guid.NewGuid(), user, taskId, listId, "Stretch"),
            new SetTaskRecurrence(Guid.NewGuid(), user, taskId, RecurrenceRule.Daily(UtcToday.AddDays(-3))));
        return taskId;
    }
}
