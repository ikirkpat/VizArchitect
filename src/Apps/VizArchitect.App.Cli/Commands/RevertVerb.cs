using System.CommandLine;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// Builds a group's <c>revert</c> verb: it names an item the group's usual way, reverts the open
/// plan's change to it and everything inside it, saves, and answers with nothing.
/// </summary>
public sealed class RevertVerb
{
  private readonly CliOptions options;
  private readonly SystemFolderRunner runner;

  /// <summary>
  /// Creates the builder.
  /// </summary>
  public RevertVerb(CliOptions options, SystemFolderRunner runner)
  {
    this.options = options;
    this.runner = runner;
  }

  /// <summary>
  /// Builds the verb. The caller adds any options <paramref name="itemOf"/> reads.
  /// </summary>
  /// <param name="description">What the verb does, for help.</param>
  /// <param name="itemOf">The item to revert, from what was typed and the open system.</param>
  /// <param name="arguments">The arguments that name the item.</param>
  public CliCommand Build(string description, Func<ParseResult, IOpenSystem, PlanItemRef> itemOf, params Argument<string>[] arguments)
  {
    CliCommand command = new CliCommand(
      CommandNames.Revert,
      description,
      CliText.EmptyResult,
      ResultFields.Empty,
      CommandFailures.Change);

    foreach (Argument<string> argument in arguments)
    {
      command.Add(argument);
    }

    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      return runner.Change(
        call,
        openSystem => openSystem.RevertPlanItem(itemOf(parseResult, openSystem)),
        openSystem => new EmptyOutput());
    });

    return command;
  }
}
