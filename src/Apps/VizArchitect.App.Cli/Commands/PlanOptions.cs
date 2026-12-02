using System.CommandLine;
using VizArchitect.App.Cli.Text;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// The plan options <c>system edit</c> takes: <c>--start-plan</c>, <c>--plan-new-id</c>,
/// <c>--plan-title</c>, <c>--plan-description</c>, <c>--plan-link</c> and <c>--delete-plan</c>.
/// </summary>
public sealed class PlanOptions
{
  private readonly Option<string?> startPlan = new Option<string?>(OptionNames.StartPlan) { Description = CliText.StartPlanOption };
  private readonly Option<string?> newId = new Option<string?>(OptionNames.PlanNewId) { Description = CliText.PlanNewIdOption };
  private readonly Option<string?> title = new Option<string?>(OptionNames.PlanTitle) { Description = CliText.PlanTitleOption };
  private readonly Option<string?> description = new Option<string?>(OptionNames.PlanDescription) { Description = CliText.PlanDescriptionOption };
  private readonly Option<string[]> links = new Option<string[]>(OptionNames.PlanLink) { Description = CliText.PlanLinkOption };
  private readonly Option<bool> delete = new Option<bool>(OptionNames.DeletePlan) { Description = CliText.DeletePlanOption };

  /// <summary>
  /// Adds the options to a command.
  /// </summary>
  public void AddTo(Command command)
  {
    command.Add(startPlan);
    command.Add(newId);
    command.Add(title);
    command.Add(description);
    command.Add(links);
    command.Add(delete);
  }

  /// <summary>
  /// Reads what the options ask for.
  /// </summary>
  public PlanEdit Read(ParseResult parseResult)
  {
    string? startPlanId = parseResult.GetValue(startPlan);
    string? newIdText = parseResult.GetValue(newId);
    string? titleText = parseResult.GetValue(title);
    string? descriptionText = parseResult.GetValue(description);
    string[] linkTexts = parseResult.GetValue(links) ?? Array.Empty<string>();
    bool isDelete = parseResult.GetValue(delete);
    return new PlanEdit(startPlanId, newIdText, titleText, descriptionText, linkTexts, isDelete);
  }
}
