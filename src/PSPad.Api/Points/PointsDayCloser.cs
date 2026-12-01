using MongoDB.Driver;
using PSPad.Abstractions;
using PSPad.Api.Commands;
using PSPad.Infrastructure.Mongo;
using PSPad.Module.Identity;
using PSPad.Module.Tasks.Points;
using PSPad.Module.Tasks.Today;

namespace PSPad.Api.Points;

public sealed class PointsDayCloser(MongoContext context, CommandDispatcher dispatcher, ILogger<PointsDayCloser> logger)
{
    public const string ProgressCollection = "pointsprogress";

    public async Task RunAsync(DateTimeOffset now, CancellationToken ct)
    {
        var entries = context.Collection<PointEntry>();
        var userIds = await entries.Distinct(entry => entry.UserId, FilterDefinition<PointEntry>.Empty)
            .ToListAsync(ct);

        foreach (var userId in userIds)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                await CloseForAsync(userId, now, ct);
            }
            catch (Exception exception) when (!ct.IsCancellationRequested)
            {
                logger.LogError(exception, "Closing points days failed for user {UserId}; the next run retries", userId);
            }
        }
    }

    async Task CloseForAsync(Guid userId, DateTimeOffset now, CancellationToken ct)
    {
        var progress = context.Collection<PointsProgress>(ProgressCollection);
        var seen = (await progress.Find(row => row.Id == userId).FirstOrDefaultAsync(ct))?.Seq ?? 0;

        var rows = await context.Collection<PointEntry>()
            .Find(entry => entry.UserId == userId)
            .Project(entry => new { entry.Day, entry.Seq })
            .ToListAsync(ct);
        if (rows.Count == 0)
        {
            return;
        }

        var changed = rows.Where(entry => entry.Seq > seen).ToList();
        var latest = await context.Collection<PointsDay>()
            .Find(day => day.UserId == userId)
            .SortByDescending(day => day.Day)
            .Limit(1)
            .Project(day => (DateOnly?)day.Day)
            .FirstOrDefaultAsync(ct);

        var start = latest?.AddDays(1) ?? rows.Min(entry => entry.Day);
        if (changed.Count > 0)
        {
            start = start < changed.Min(entry => entry.Day) ? start : changed.Min(entry => entry.Day);
        }

        var yesterday = await YesterdayAsync(userId, now, ct);
        for (var day = start; day <= yesterday; day = day.AddDays(1))
        {
            var result = await dispatcher.RunAsync(new ClosePointsDay(Guid.NewGuid(), userId, day), ct);
            if (!result.Accepted)
            {
                throw new InvalidOperationException($"Closing {day} was rejected: {result.Rejection}");
            }
        }

        if (changed.Count > 0)
        {
            await progress.ReplaceOneAsync(
                row => row.Id == userId,
                new PointsProgress { Id = userId, UserId = userId, Seq = changed.Max(entry => entry.Seq) },
                new ReplaceOptions { IsUpsert = true },
                ct);
        }
    }

    async Task<DateOnly> YesterdayAsync(Guid userId, DateTimeOffset now, CancellationToken ct)
    {
        var user = await context.Collection<User>().Find(candidate => candidate.Id == userId).FirstOrDefaultAsync(ct);
        return TodayRule.TodayIn(now, ZoneOf(user?.TimeZone)).AddDays(-1);
    }

    static TimeZoneInfo ZoneOf(string? id)
    {
        try
        {
            return id is null ? TimeZoneInfo.Utc : TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch (Exception exception) when (exception is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }
}
