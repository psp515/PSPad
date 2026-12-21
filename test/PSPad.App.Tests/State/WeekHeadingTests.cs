using PSPad.App.Resources;
using PSPad.App.State;
using PSPad.App.Tests.Localization;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State;

[UnitTest]
[Collection("Culture")]
public class WeekHeadingTests : IDisposable
{
    static readonly DateOnly Thursday = new(2026, 10, 8);

    readonly CultureScope _culture = new("en-GB");

    public void Dispose() => _culture.Dispose();

    [Fact]
    public void ANearbyDayIsNamedRelativelyWithItsWeek()
    {
        Assert.Equal("Today · Thu, 8 Oct", Label(Thursday));
        Assert.Equal("Tomorrow · Fri, 9 Oct", Label(Thursday.AddDays(1)));
        Assert.Equal("Today · Week 41 · 5 to do", Caption(Thursday, 5));
        Assert.Equal("Tomorrow · Week 41 · 1 to do", Caption(Thursday.AddDays(1), 1));
    }

    [Fact]
    public void APastDayCaptionCountsNothingToDo()
    {
        Assert.Equal("Yesterday · Week 41", Caption(Thursday.AddDays(-1), 3));
        Assert.Equal("Week 40", Caption(Thursday.AddDays(-7), 3));
    }

    [Fact]
    public void TheTitleIsShortOnAPhoneAndLongOnAComputer()
    {
        Assert.Equal("Thu, 8 Oct", WeekHeading.ShortTitle(Thursday, Thursday));
        Assert.Equal("Thursday, 8 October", WeekHeading.LongTitle(Thursday, Thursday));
        Assert.Equal("Sunday, 3 January 2027", WeekHeading.LongTitle(new DateOnly(2027, 1, 3), Thursday));
    }

    [Fact]
    public void AFarDayIsNamedAlone()
    {
        Assert.Equal("Mon, 2 Nov", Label(new DateOnly(2026, 11, 2)));
        Assert.Equal("Week 45 · 2 to do", Caption(new DateOnly(2026, 11, 2), 2));
    }

    [Fact]
    public void ADayInAnotherYearCarriesItsYearAndItsIsoWeek()
    {
        Assert.Equal("Sun, 3 Jan 2027", Label(new DateOnly(2027, 1, 3)));
        Assert.Equal("Sun, 3 Jan 2027", WeekHeading.ShortTitle(new DateOnly(2027, 1, 3), Thursday));
        Assert.Equal("Week 53 · 0 to do", Caption(new DateOnly(2027, 1, 3), 0));
    }

    [Theory]
    [InlineData(2026, 10, 9, "Jutro · pt., 9 paź")]
    [InlineData(2026, 11, 2, "pon., 2 lis")]
    [InlineData(2027, 1, 4, "pon., 4 sty 2027")]
    public void EverythingTheHeadingSaysIsInOneCulture(int year, int month, int day, string label)
    {
        CultureScope.Use("pl-PL");

        Assert.Equal(label, Label(new DateOnly(year, month, day)));
        Assert.Equal("Tydzień 42 · 3 do zrobienia", Caption(new DateOnly(2026, 10, 18), 3));
        Assert.Equal("czwartek, 8 października", WeekHeading.LongTitle(Thursday, Thursday));
    }

    static string Label(DateOnly day) => WeekHeading.Label(day, Thursday, TestLocalizers.For<SharedStrings>());

    static string Caption(DateOnly day, int toDo) =>
        WeekHeading.Caption(day, Thursday, toDo, TestLocalizers.For<SharedStrings>(), TestLocalizers.For<TodayStrings>());
}
