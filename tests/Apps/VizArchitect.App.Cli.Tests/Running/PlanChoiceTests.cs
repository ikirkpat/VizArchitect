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
    string? planId = PlanChoice.From(" from-option ", false, environment);

    // Then
    Assert.Equal("from-option", planId);
  }

  [Fact]
  public void From_FallsBackToVizarchitectPlan()
  {
    // Given
    Func<string, string?> environment = EnvironmentWithPlan(" from-environment ");

    // When
    string? planId = PlanChoice.From(null, false, environment);

    // Then
    Assert.Equal("from-environment", planId);
  }

  [Fact]
  public void From_NoPlanIgnoresTheVariable()
  {
    // Given
    Func<string, string?> environment = EnvironmentWithPlan("from-environment");

    // When
    string? planId = PlanChoice.From(null, true, environment);

    // Then
    Assert.Null(planId);
  }

  [Fact]
  public void From_BlankIsNull()
  {
    // Given
    Func<string, string?> environment = EnvironmentWithPlan("  ");

    // When
    string? planId = PlanChoice.From(" ", false, environment);

    // Then
    Assert.Null(planId);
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
