using System.Text.Json.Serialization;
using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed class PointsDay : Aggregate
{
    [JsonInclude]
    public DateOnly Day { get; private set; }

    [JsonInclude]
    public int Result { get; private set; }

    [JsonInclude]
    public int Plus { get; private set; }

    [JsonInclude]
    public int Minus { get; private set; }

    public static IReadOnlyList<DomainEvent> Decide(PointsDay? day, ClosePointsDay command, DateTimeOffset at, PointsDay? previous, IReadOnlyList<PointEntry> dayEntries)
    {
        var live = dayEntries.Where(entry => !entry.Deleted && entry.Day <= command.Day).ToList();
        var result = live.Where(entry => entry.Day == command.Day && entry.CountsTowardDay).Sum(entry => entry.Points);
        var pools = PointsLedger.Compute(live, previous, command.Day.AddDays(1));

        return day is { } existing && existing.Result == result && existing.Plus == pools.Plus && existing.Minus == pools.Minus
            ? []
            : [new PointsDayClosed(PointIds.Day(command.UserId, command.Day), command.UserId, at, command.Day, result, pools.Plus, pools.Minus)];
    }

    protected override void When(DomainEvent @event)
    {
        if (@event is PointsDayClosed closed)
        {
            Id = closed.AggregateId;
            UserId = closed.UserId;
            Day = closed.Day;
            Result = closed.Result;
            Plus = closed.Plus;
            Minus = closed.Minus;
        }
    }
}
