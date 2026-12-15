using PSPad.App.State;
using PSPad.TestInfrastructure;

namespace PSPad.App.Tests.State;

[UnitTest]
public class FixedCostQueryTests
{
    static readonly Guid BudgetId = Guid.NewGuid();

    [Fact]
    public void AFixedCostRoundTrips()
    {
        var costId = Guid.NewGuid();

        var uri = FixedCostQuery.For("http://localhost/budgets/x/fixed?entry=1", costId);

        Assert.Equal($"http://localhost/budgets/x/fixed?fixedcost={costId}", uri);
        Assert.Equal(costId, FixedCostQuery.From(uri));
        Assert.Null(FixedCostQuery.NewFrom(uri));
    }

    [Fact]
    public void ANewFixedCostCarriesItsBudgetAndAnOptionalTask()
    {
        var taskId = Guid.NewGuid();

        var plain = FixedCostQuery.ForNew("http://localhost/budgets/x/fixed", BudgetId);
        var preset = FixedCostQuery.ForNew("http://localhost/lists/y?task=1", BudgetId, taskId);

        Assert.Equal<(Guid, Guid?)?>((BudgetId, null), FixedCostQuery.NewFrom(plain));
        Assert.Equal<(Guid, Guid?)?>((BudgetId, taskId), FixedCostQuery.NewFrom(preset));
        Assert.Null(FixedCostQuery.From(preset));
    }

    [Fact]
    public void ANewFixedCostOpensNoOtherPanel()
    {
        var uri = FixedCostQuery.ForNew("http://localhost/budgets/x/fixed", BudgetId, Guid.NewGuid());

        Assert.Null(BudgetQuery.From(uri));
        Assert.False(BudgetQuery.IsNew(uri));
        Assert.Null(TaskQuery.From(uri));
    }

    [Theory]
    [InlineData("http://localhost/budgets/x/fixed")]
    [InlineData("http://localhost/budgets/x/fixed?fixedcost=nope")]
    [InlineData("http://localhost/budgets/x/fixed?fixedcost=new&costbudget=nope")]
    public void AnythingElseOpensNothing(string uri)
    {
        Assert.Null(FixedCostQuery.From(uri));
        Assert.Null(FixedCostQuery.NewFrom(uri));
    }
}
