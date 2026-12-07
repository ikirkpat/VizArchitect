using System.CommandLine;
using VizArchitect.App.Cli.Text;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// The options of <c>plan start</c> (<c>--title</c>, required, <c>--description</c>,
/// <c>--link</c> and <c>--path</c>) or of <c>plan edit</c> (<c>--new-id</c>, <c>--title</c>,
/// <c>--description</c> and <c>--link</c>).
/// </summary>
public sealed class PlanOptions
{
  private readonly Option<string?> title;
  private readonly Option<string?> description = new Option<string?>(OptionNames.Description) { Description = CliText.PlanDescriptionOption };
  private readonly Option<string[]> links = new Option<string[]>(OptionNames.Link) { Description = CliText.PlanLinkOption };
  private readonly Option<string?>? newId;
  private readonly Option<string?>? path;

  private PlanOptions(bool isStart)
  {
    title = new Option<string?>(OptionNames.Title) { Description = CliText.PlanTitleOption, Required = isStart };
    if (isStart)
    {
      path = new Option<string?>(OptionNames.Path) { Description = CliText.PlanPathOption };
      return;
    }

    newId = new Option<string?>(OptionNames.NewId) { Description = CliText.PlanNewIdOption };
  }

  /// <summary>The options of <c>plan start</c>.</summary>
  public static PlanOptions ForStart() => new PlanOptions(true);

  /// <summary>The options of <c>plan edit</c>.</summary>
  public static PlanOptions ForEdit() => new PlanOptions(false);

  /// <summary>
  /// Adds the options to a command.
  /// </summary>
  public void AddTo(Command command)
  {
    if (newId is not null)
    {
      command.Add(newId);
    }

    command.Add(title);
    command.Add(description);
    command.Add(links);
    if (path is not null)
    {
      command.Add(path);
    }
  }

  /// <summary>
  /// Reads what the options ask for.
  /// </summary>
  public PlanEdit Read(ParseResult parseResult)
  {
    string? newIdText = newId is null ? null : parseResult.GetValue(newId);
    string? titleText = parseResult.GetValue(title);
    string? descriptionText = parseResult.GetValue(description);
    string[] linkTexts = parseResult.GetValue(links) ?? Array.Empty<string>();
    string? pathText = path is null ? null : parseResult.GetValue(path);
    return new PlanEdit(newIdText, titleText, descriptionText, linkTexts, pathText);
  }
}
