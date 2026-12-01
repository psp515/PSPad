using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using PSPad.Api.Points;
using PSPad.Contracts;
using PSPad.Api.Identity;
using PSPad.Module.Tasks.Points;
using PSPad.TestInfrastructure;

namespace PSPad.Api.Tests.Points;

[IntegrationTest]
[Collection(MongoCollection.Name)]
public class PointsDayCloserTests(MongoFixture fixture)
{
    static CancellationToken Ct => global::Xunit.TestContext.Current.CancellationToken;

    static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow.Date);

    static DateTimeOffset Noon(DateOnly day) => new(day.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);

    static async Task<(HttpClient Client, Guid User)> SignIn(ApiFactory factory, string? zone = null)
    {
        var client = factory.ClientFor(Guid.NewGuid().ToString());
        if (zone is not null)
        {
            client.DefaultRequestHeaders.Remove("X-Test-Zone");
            client.DefaultRequestHeaders.Add(TimeZoneHint.Header, zone);
        }

        var user = (await client.GetFromJsonAsync<MeResponse>("/api/me", Ct))!.UserId;
        return (client, user);
    }

    static Task Record(HttpClient client, Guid user, int points, DateOnly day) =>
        PointsHttp.Send(client, new RecordBehaviour(Guid.NewGuid(), user, Guid.NewGuid(), points, day, "x"));

    static async Task Close(ApiFactory factory, DateTimeOffset now)
    {
        using var scope = factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<PointsDayCloser>().RunAsync(now, Ct);
    }

    async Task<List<PointsDay>> Days(Guid user) =>
        (await Persistence.TestContext.For(fixture).Collection<PointsDay>()
            .Find(day => day.UserId == user).ToListAsync(Ct)).OrderBy(day => day.Day).ToList();

    [Fact]
    public async Task ClosesEachFinishedDayWithCumulatedPools()
    {
        await using var factory = new ApiFactory(fixture);
        var (client, user) = await SignIn(factory);
        await Record(client, user, -4, Today.AddDays(-1));
        await Record(client, user, 10, Today);

        await Close(factory, Noon(Today.AddDays(1)));

        var days = await Days(user);
        Assert.Equal([Today.AddDays(-1), Today], days.Select(day => day.Day));
        Assert.Equal((-4, 0, 4), (days[0].Result, days[0].Plus, days[0].Minus));
        Assert.Equal((10, 10, 4), (days[1].Result, days[1].Plus, days[1].Minus));
    }

    [Fact]
    public async Task ASecondRunChangesNothing()
    {
        await using var factory = new ApiFactory(fixture);
        var (client, user) = await SignIn(factory);
        await Record(client, user, 10, Today);
        await Close(factory, Noon(Today.AddDays(1)));
        var before = await Days(user);

        await Close(factory, Noon(Today.AddDays(1)));

        var after = await Days(user);
        Assert.Equal(before.Select(day => (day.Day, day.Seq, day.Version)), after.Select(day => (day.Day, day.Seq, day.Version)));
    }

    [Fact]
    public async Task ADayStillRunningIsNotClosed()
    {
        await using var factory = new ApiFactory(fixture);
        var (client, user) = await SignIn(factory);
        await Record(client, user, 10, Today);

        await Close(factory, Noon(Today));

        Assert.Empty(await Days(user));
    }

    [Fact]
    public async Task ADaysWithoutEntriesBetweenClosedDaysAreCovered()
    {
        await using var factory = new ApiFactory(fixture);
        var (client, user) = await SignIn(factory);
        await Record(client, user, -4, Today.AddDays(-4));
        await Close(factory, Noon(Today.AddDays(-3)));
        Assert.Single(await Days(user));
        await Record(client, user, 10, Today);

        await Close(factory, Noon(Today.AddDays(1)));

        var days = await Days(user);
        Assert.Equal(5, days.Count);
        Assert.Equal([0, 0, 0, 10], days.Skip(1).Select(day => day.Result));
        Assert.Equal([4, 4, 4, 4], days.Skip(1).Select(day => day.Minus));
        Assert.Equal([0, 0, 0, 10], days.Skip(1).Select(day => day.Plus));
    }

    [Fact]
    public async Task ALateEntryReclosesItsDayAndEveryLaterSnapshot()
    {
        await using var factory = new ApiFactory(fixture);
        var (client, user) = await SignIn(factory);
        await Record(client, user, 6, Today.AddDays(-3));
        await Close(factory, Noon(Today.AddDays(1)));
        Assert.Equal([6, 6, 6, 6], (await Days(user)).Select(day => day.Plus).Take(4));

        await Record(client, user, 4, Today.AddDays(-2));
        await Close(factory, Noon(Today.AddDays(1)));

        var days = await Days(user);
        Assert.Equal([6, 4, 0, 0], days.Select(day => day.Result));
        Assert.Equal([6, 10, 10, 10], days.Select(day => day.Plus));
    }

    [Fact]
    public async Task ADeletedEntryReclosesFromItsDay()
    {
        await using var factory = new ApiFactory(fixture);
        var (client, user) = await SignIn(factory);
        var entryId = Guid.NewGuid();
        await PointsHttp.Send(client, new RecordBehaviour(Guid.NewGuid(), user, entryId, 6, Today.AddDays(-2), "x"));
        await Close(factory, Noon(Today.AddDays(1)));

        await PointsHttp.Send(client, new DeletePointEntry(Guid.NewGuid(), user, entryId));
        await Close(factory, Noon(Today.AddDays(1)));

        Assert.All(await Days(user), day => Assert.Equal((0, 0), (day.Plus, day.Minus)));
    }

    [Fact]
    public async Task YesterdayFollowsTheUsersZone()
    {
        await using var factory = new ApiFactory(fixture);
        var (client, user) = await SignIn(factory, "Pacific/Auckland");
        await Record(client, user, 5, Today);

        await Close(factory, new DateTimeOffset(Today.ToDateTime(new TimeOnly(20, 0)), TimeSpan.Zero));

        Assert.Equal(Today, Assert.Single(await Days(user)).Day);
    }

    [Fact]
    public async Task AUtcUserIsNotClosedEarlyByTheSameInstant()
    {
        await using var factory = new ApiFactory(fixture);
        var (client, user) = await SignIn(factory);
        await Record(client, user, 5, Today);

        await Close(factory, new DateTimeOffset(Today.ToDateTime(new TimeOnly(20, 0)), TimeSpan.Zero));

        Assert.Empty(await Days(user));
    }
}
