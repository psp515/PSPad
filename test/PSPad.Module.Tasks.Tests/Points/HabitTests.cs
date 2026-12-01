using PSPad.Abstractions;
using PSPad.Module.Tasks.Points;
using PSPad.TestInfrastructure;

namespace PSPad.Module.Tasks.Tests.Points;

[UnitTest]
public class HabitTests
{
    static readonly Guid User = Guid.Parse("11111111-1111-1111-1111-111111111111");
    static readonly Guid Stranger = Guid.Parse("22222222-2222-2222-2222-222222222222");
    static readonly DateTimeOffset Now = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);

    static Habit Existing(int points = 2)
    {
        var habit = new Habit();
        habit.ApplyAll(Habit.Decide(null, new CreateHabit(Guid.NewGuid(), User, Guid.NewGuid(), "Water", points, true), Now));
        return habit;
    }

    [Fact]
    public void AHabitIsCreatedWithItsValueAndMyDayFlag()
    {
        var habit = Existing(-10);
        Assert.Equal("Water", habit.Name);
        Assert.Equal(-10, habit.Points);
        Assert.True(habit.ShowOnMyDay);
        Assert.Equal(User, habit.UserId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1001)]
    [InlineData(-1001)]
    public void AValueOutsideTheRangeOrZeroIsRejected(int points)
    {
        var rejection = Assert.Throws<DomainRejectedException>(() =>
            Habit.Decide(null, new CreateHabit(Guid.NewGuid(), User, Guid.NewGuid(), "Water", points, false), Now));
        Assert.Equal("A habit is worth −1000 to 1000 points, never 0.", rejection.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ABlankNameIsRejected(string name) =>
        Assert.Throws<DomainRejectedException>(() =>
            Habit.Decide(null, new CreateHabit(Guid.NewGuid(), User, Guid.NewGuid(), name, 2, false), Now));

    [Fact]
    public void ANameOver64CharactersIsRejected()
    {
        var rejection = Assert.Throws<DomainRejectedException>(() =>
            Habit.Decide(null, new CreateHabit(Guid.NewGuid(), User, Guid.NewGuid(), new string('a', 65), 2, false), Now));
        Assert.Equal("A habit's name can be at most 64 characters.", rejection.Message);
    }

    [Fact]
    public void AName64CharactersLongIsAccepted()
    {
        var habit = new Habit();
        habit.ApplyAll(Habit.Decide(null, new CreateHabit(Guid.NewGuid(), User, Guid.NewGuid(), new string('a', 64), 2, false), Now));
        Assert.Equal(64, habit.Name.Length);
    }

    [Fact]
    public void RenamingTrimsAndSettingTheSameValueChangesNothing()
    {
        var habit = Existing();
        habit.ApplyAll(Habit.Decide(habit, new RenameHabit(Guid.NewGuid(), User, habit.Id, "  Glass of water "), Now));
        Assert.Equal("Glass of water", habit.Name);
        Assert.Empty(Habit.Decide(habit, new SetHabitPoints(Guid.NewGuid(), User, habit.Id, 2), Now));
    }

    [Fact]
    public void TheValueAndTheMyDayFlagChange()
    {
        var habit = Existing();
        habit.ApplyAll(Habit.Decide(habit, new SetHabitPoints(Guid.NewGuid(), User, habit.Id, 5), Now));
        habit.ApplyAll(Habit.Decide(habit, new ShowHabitOnMyDay(Guid.NewGuid(), User, habit.Id, false), Now));
        Assert.Equal(5, habit.Points);
        Assert.False(habit.ShowOnMyDay);
    }

    [Fact]
    public void AnotherPersonCannotChangeAHabit() =>
        Assert.Throws<DomainRejectedException>(() =>
            Habit.Decide(Existing(), new RenameHabit(Guid.NewGuid(), Stranger, Guid.NewGuid(), "Mine"), Now));

    [Fact]
    public void ADeletedHabitIsGoneForEveryCommand()
    {
        var habit = Existing();
        habit.ApplyAll(Habit.Decide(habit, new DeleteHabit(Guid.NewGuid(), User, habit.Id), Now));
        Assert.True(habit.Deleted);
        Assert.Throws<DomainRejectedException>(() =>
            Habit.Decide(habit, new RenameHabit(Guid.NewGuid(), User, habit.Id, "Again"), Now));
    }
}
