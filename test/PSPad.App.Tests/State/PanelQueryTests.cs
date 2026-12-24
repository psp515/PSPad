using PSPad.App.State;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State;

[UnitTest]
public class PanelQueryTests
{
    [Fact]
    public void ClosingAPanelKeepsTheDay()
    {
        var uri = $"https://pspad.local/?day=2026-12-24&task={Guid.NewGuid()}";

        Assert.Equal("https://pspad.local/?day=2026-12-24", PanelQuery.Without(uri));
    }

    [Fact]
    public void ClosingAPanelKeepsTheYear()
    {
        var uri = $"https://pspad.local/goals?year=2025&goal={Guid.NewGuid()}";

        Assert.Equal("https://pspad.local/goals?year=2025", PanelQuery.Without(uri));
    }

    [Fact]
    public void ClosingAPanelKeepsBothDayAndYear()
    {
        var uri = $"https://pspad.local/?day=2026-12-24&year=2025&task={Guid.NewGuid()}";

        Assert.Equal("https://pspad.local/?day=2026-12-24&year=2025", PanelQuery.Without(uri));
    }

    [Fact]
    public void ClosingAPanelDropsEverythingElse()
    {
        var uri = $"https://pspad.local/?task={Guid.NewGuid()}&goal=new";

        Assert.Equal("https://pspad.local/", PanelQuery.Without(uri));
    }
}
