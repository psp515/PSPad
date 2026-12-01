using System.Text.Json.Serialization;
using PSPad.Abstractions;

namespace PSPad.Module.Tasks.Points;

public sealed class Habit : Aggregate
{
    [JsonInclude]
    public string Name { get; private set; } = "";

    [JsonInclude]
    public int Points { get; private set; }

    [JsonInclude]
    public bool ShowOnMyDay { get; private set; }

    public static IReadOnlyList<DomainEvent> Decide(Habit? habit, ICommand command, DateTimeOffset at)
    {
        switch (command)
        {
            case CreateHabit create:
                if (habit is not null)
                {
                    throw new DomainRejectedException("That habit already exists.");
                }

                return [new HabitCreated(create.HabitId, create.UserId, at, RequireName(create.Name), RequirePoints(create.Points), create.ShowOnMyDay)];

            case RenameHabit rename:
                var renaming = Require(habit, rename.UserId);
                var name = RequireName(rename.Name);
                return renaming.Name == name ? [] : [new HabitRenamed(renaming.Id, rename.UserId, at, name)];

            case SetHabitPoints set:
                var setting = Require(habit, set.UserId);
                var points = RequirePoints(set.Points);
                return setting.Points == points ? [] : [new HabitPointsSet(setting.Id, set.UserId, at, points)];

            case ShowHabitOnMyDay show:
                var showing = Require(habit, show.UserId);
                return showing.ShowOnMyDay == show.Show ? [] : [new HabitShownOnMyDay(showing.Id, show.UserId, at, show.Show)];

            case DeleteHabit delete:
                var deleting = Require(habit, delete.UserId);
                return [new HabitDeleted(deleting.Id, delete.UserId, at)];

            default:
                throw new DomainRejectedException($"A habit cannot handle {command.GetType().Name}.");
        }
    }

    static int RequirePoints(int points) =>
        points is 0 or > PointsLimits.MostPoints or < -PointsLimits.MostPoints
            ? throw new DomainRejectedException("A habit is worth −1000 to 1000 points, never 0.")
            : points;

    static string RequireName(string name)
    {
        var trimmed = name.Trim();
        return trimmed.Length is 0
            ? throw new DomainRejectedException("A habit needs a name.")
            : ContentLimits.Within(trimmed, ContentLimits.Name, "A habit's name");
    }

    static Habit Require(Habit? habit, Guid userId) =>
        habit is { Deleted: false } && habit.UserId == userId
            ? habit
            : throw new DomainRejectedException("That habit no longer exists.");

    protected override void When(DomainEvent @event)
    {
        switch (@event)
        {
            case HabitCreated created:
                Id = created.AggregateId;
                UserId = created.UserId;
                Name = created.Name;
                Points = created.Points;
                ShowOnMyDay = created.ShowOnMyDay;
                break;
            case HabitRenamed renamed:
                Name = renamed.Name;
                break;
            case HabitPointsSet set:
                Points = set.Points;
                break;
            case HabitShownOnMyDay shown:
                ShowOnMyDay = shown.Show;
                break;
            case HabitDeleted:
                Deleted = true;
                break;
        }
    }
}
