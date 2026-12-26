using System.CommandLine;
using System.CommandLine.Parsing;
using VizArchitect.App.Cli.Text;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// Checks which options a command was given, so the ones that don't fit together fail as usage.
/// </summary>
public static class GivenOptions
{
  /// <summary>
  /// Whether an option was typed, rather than left to its default.
  /// </summary>
  public static bool IsGiven(CommandResult result, Option option) => result.GetResult(option) is { Implicit: false };

  /// <summary>
  /// Fails as usage when an option is given with any of the others.
  /// </summary>
  public static void RefuseTogether(Command command, Option option, params Option[] others)
  {
    command.Validators.Add(result =>
    {
      foreach (Option other in others.Where(other => IsGiven(result, option) && IsGiven(result, other)))
      {
        result.AddError(string.Format(CliText.OptionsDontGoTogetherFormat, option.Name, other.Name));
      }
    });
  }

  /// <summary>
  /// Fails as usage when only one of two options is given.
  /// </summary>
  public static void RequireTogether(Command command, Option first, Option second)
  {
    command.Validators.Add(result =>
    {
      if (IsGiven(result, first) != IsGiven(result, second))
      {
        result.AddError(string.Format(CliText.OptionsGoTogetherFormat, first.Name, second.Name));
      }
    });
  }
}
