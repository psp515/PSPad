using MudBlazor.Utilities;
using PSPad.App.Theme;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests;

[UnitTest]
public class BootScreenTests
{
    static readonly string Markup = File.ReadAllText(PathToIndex());
    static readonly string Program = File.ReadAllText(PathToProgram());

    [Fact]
    public void ItCarriesTheBrandTiles()
    {
        Assert.Contains("<rect x=\"112\" y=\"112\" width=\"132\" height=\"288\" rx=\"40\" fill=\"#F2B84B\" />", Markup);
        Assert.Contains("<rect x=\"268\" y=\"112\" width=\"132\" height=\"132\" rx=\"36\" fill=\"#F2B84B\" />", Markup);
        Assert.Contains("<rect class=\"pspad-boot-tile\" x=\"268\" y=\"268\" width=\"132\" height=\"132\" rx=\"36\" fill=\"#4A4234\" />", Markup);
    }

    [Fact]
    public void ItKeepsNoTemplateLoaderLeftovers()
    {
        Assert.DoesNotContain("loading-progress", Markup);
    }

    [Fact]
    public void ItStampsTheStoredThemeBeforeFirstPaint()
    {
        Assert.Contains("pspad.theme", Markup);
    }

    [Fact]
    public void ItScopesBootStylesToBootWrapperNotAppElement()
    {
        Assert.Contains(".pspad-boot {", Markup);
        Assert.DoesNotContain("#app {", Markup);
    }

    [Fact]
    public void ItKeepsTheSplashOutsideTheAppElementSoBlazorCannotDropIt()
    {
        var app = Markup.IndexOf("<div id=\"app\">", StringComparison.Ordinal);
        var boot = Markup.IndexOf("class=\"pspad-boot\"", StringComparison.Ordinal);

        Assert.True(boot > 0);
        Assert.True(boot < app || Markup.IndexOf("</div>", app, StringComparison.Ordinal) < boot);
    }

    [Fact]
    public void TheTeardownTargetsTheStaticSplashByIdSoItNeverRemovesABlazorOwnedBrandSplash()
    {
        Assert.Contains("<div id=\"pspad-boot\" class=\"pspad-boot\">", Markup);
        Assert.Contains("document.getElementById('pspad-boot')", Markup);
        Assert.DoesNotContain("querySelector('.pspad-boot')", Markup);
    }

    [Fact]
    public void ItDefinesTheSplashTeardownInlineSoNoModuleLoadCanFailBeforeIt()
    {
        Assert.Contains("window.pspadBoot", Markup);
        Assert.DoesNotContain("js/boot.js", Markup);
    }

    [Fact]
    public void TheClientLeavesTheTeardownToTheFirstScreenRatherThanTheBoot()
    {
        Assert.DoesNotContain("pspadBoot.done", Program);
        Assert.DoesNotContain("boot.js", Program);
    }

    [Fact]
    public void TheSplashReleasesItselfWhenNoScreenEverClaimsIt()
    {
        Assert.Contains("setTimeout(window.pspadBoot.done", Markup);
    }

    [Theory]
    [InlineData(false, ":root { --pspad-boot-bg: ")]
    [InlineData(true, "[data-theme=\"dark\"] { --pspad-boot-bg: ")]
    public void TheSplashPaintsTheAmberGround(bool dark, string rule)
    {
        var theme = PSPadTheme.For(Accent.Amber);
        var ground = PSPadTheme.NeutralsOf(theme, dark).Background.ToString(MudColorOutputFormats.Hex);

        Assert.Contains($"{rule}{ground};", Markup, StringComparison.OrdinalIgnoreCase);
    }

    static string PathToProgram() => Path.Combine(AppRoot(), "Program.cs");

    static string PathToIndex() => Path.Combine(AppRoot(), "wwwroot", "index.html");

    static string AppRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "src")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory!.FullName, "src", "PSPad.App");
    }
}
