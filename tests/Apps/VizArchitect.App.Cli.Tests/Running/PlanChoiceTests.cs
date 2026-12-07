using VizArchitect.App.Cli.Running;

namespace VizArchitect.App.Cli.Tests.Running;

public class PlanChoiceTests
{
  [Fact]
  public void From_OptionWins()
  {
    // Given
    Func<string, string?> environment = EnvironmentWithPlan("from-environment");

    // When
    PlanArgument? plan = PlanChoice.From(" from-option ", false, environment);

    // Then
    Assert.Equal("from-option", plan?.Text);
  }

  [Fact]
  public void From_FallsBackToVizarchitectPlan()
  {
    // Given
    Func<string, string?> environment = EnvironmentWithPlan(" from-environment ");

    // When
    PlanArgument? plan = PlanChoice.From(null, false, environment);

    // Then
    Assert.Equal("from-environment", plan?.Text);
  }

  [Fact]
  public void From_NoPlanIgnoresTheVariable()
  {
    // Given
    Func<string, string?> environment = EnvironmentWithPlan("from-environment");

    // When
    PlanArgument? plan = PlanChoice.From(null, true, environment);

    // Then
    Assert.Null(plan);
  }

  [Fact]
  public void From_BlankIsNull()
  {
    // Given
    Func<string, string?> environment = EnvironmentWithPlan("  ");

    // When
    PlanArgument? plan = PlanChoice.From(" ", false, environment);

    // Then
    Assert.Null(plan);
  }

  [Fact]
  public void From_AValueEndingInVap_IsAFile()
  {
    // Given
    Func<string, string?> environment = EnvironmentWithPlan("from-environment");

    // When
    PlanArgument? plan = PlanChoice.From("../archive/payments.vap", false, environment);

    // Then
    Assert.True(plan?.IsFile);
    Assert.Equal("/work/archive/payments.vap", plan?.FullPath("/work/shop"));
  }

  private static Func<string, string?> EnvironmentWithPlan(string value)
  {
    Dictionary<string, string> variables = new Dictionary<string, string>
    {
      [PlanChoice.EnvironmentVariable] = value,
    };

    return name => variables.GetValueOrDefault(name);
  }
}
