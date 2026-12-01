using System.CommandLine;
using VizArchitect.App.Cli.Text;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// Builds the arguments and options every item's commands take: its ID, a new ID, its name and its
/// description. Each command gets its own instance, since an option can be required on one command
/// and not on another.
/// </summary>
public static class ItemOptions
{
  private const string IdArgumentName = "id";

  /// <summary>The item's ID, as an argument.</summary>
  public static Argument<string> IdArgument() => new Argument<string>(IdArgumentName) { Description = CliText.IdArgument };

  /// <summary>The item's ID, as an option: required when creating, kept when left out of an edit.</summary>
  public static Option<string?> Id(bool isRequired)
  {
    return new Option<string?>(OptionNames.Id)
    {
      Description = CliText.IdOption,
      Required = isRequired,
    };
  }

  /// <summary>A new ID for the item.</summary>
  public static Option<string?> NewId() => new Option<string?>(OptionNames.NewId) { Description = CliText.NewIdOption };

  /// <summary>The item's name: required when adding, kept when left out of an edit.</summary>
  public static Option<string?> Name(bool isRequired)
  {
    return new Option<string?>(OptionNames.Name)
    {
      Description = CliText.NameOption,
      Required = isRequired,
    };
  }

  /// <summary>The item's description.</summary>
  public static Option<string?> Description() => new Option<string?>(OptionNames.Description) { Description = CliText.DescriptionOption };
}
