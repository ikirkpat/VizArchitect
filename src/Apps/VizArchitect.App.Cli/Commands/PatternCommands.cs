using System.CommandLine;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// The <c>patterns</c> commands.
/// </summary>
public sealed class PatternCommands
{
  private const string GroupName = "patterns";

  private readonly CliOptions options;
  private readonly SystemFolderRunner runner;

  /// <summary>
  /// Creates the commands' builder.
  /// </summary>
  public PatternCommands(CliOptions options, SystemFolderRunner runner)
  {
    this.options = options;
    this.runner = runner;
  }

  /// <summary>
  /// Builds the <c>patterns</c> group and its commands.
  /// </summary>
  public Command Build()
  {
    Command group = new Command(GroupName, CliText.PatternsGroup);
    group.Add(BuildList());
    return group;
  }

  private Command BuildList()
  {
    CliCommand command = new CliCommand(
      CommandNames.List,
      CliText.PatternsListCommand,
      CliText.PatternsListResult,
      ResultFields.Patterns,
      CommandFailures.Read);

    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      return runner.Read(call, List);
    });

    return command;
  }

  private static PatternsOutput List(IOpenSystem openSystem)
  {
    List<PatternOutput> patterns = openSystem.IntegrationPatterns.Select(OutputMapper.PatternOf).ToList();

    List<PointsOutput> points = new List<PointsOutput>();
    foreach (ItemKind kind in Enum.GetValues<ItemKind>())
    {
      IReadOnlyList<SourcePointDto> sourcePoints = openSystem.SourcePointsOn(kind);
      if (sourcePoints.Count > 0)
      {
        points.Add(OutputMapper.PointsOf(kind, sourcePoints));
      }
    }

    return new PatternsOutput(patterns, points);
  }
}
