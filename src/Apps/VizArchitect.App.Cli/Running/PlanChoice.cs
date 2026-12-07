namespace VizArchitect.App.Cli.Running;

/// <summary>
/// Finds the plan a command runs under: none with <c>--no-plan</c>, else the <c>--plan</c> option,
/// else the <see cref="EnvironmentVariable"/> environment variable.
/// </summary>
public static class PlanChoice
{
  /// <summary>The environment variable an agent can set to the plan it works under.</summary>
  public const string EnvironmentVariable = "VIZARCHITECT_PLAN";

  /// <summary>
  /// The plan, by ID or file, trimmed, or null when the command runs on the actual state.
  /// </summary>
  /// <param name="option">The <c>--plan</c> option's value, if given.</param>
  /// <param name="isNoPlan">Whether <c>--no-plan</c> was given.</param>
  /// <param name="environment">Reads an environment variable.</param>
  public static PlanArgument? From(string? option, bool isNoPlan, Func<string, string?> environment)
  {
    if (isNoPlan)
    {
      return null;
    }

    if (!string.IsNullOrWhiteSpace(option))
    {
      return new PlanArgument(option.Trim());
    }

    string? fromEnvironment = environment(EnvironmentVariable);
    if (string.IsNullOrWhiteSpace(fromEnvironment))
    {
      return null;
    }

    return new PlanArgument(fromEnvironment.Trim());
  }
}
