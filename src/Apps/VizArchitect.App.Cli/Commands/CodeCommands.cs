using System.CommandLine;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// The <c>code</c> commands: reading build units' code, and how it's grouped.
/// </summary>
public sealed class CodeCommands
{
  private const string GroupName = "code";
  private const string GenerateName = "generate";
  private const string RefreshAllName = "refresh-all";
  private const string GroupingName = "grouping";
  private const string BuildUnitsArgumentName = "build-units";
  private const string GroupingArgumentName = "grouping";

  private readonly CliOptions options;
  private readonly SystemFolderRunner runner;

  /// <summary>
  /// Creates the commands' builder.
  /// </summary>
  public CodeCommands(CliOptions options, SystemFolderRunner runner)
  {
    this.options = options;
    this.runner = runner;
  }

  /// <summary>
  /// Builds the <c>code</c> group and its commands.
  /// </summary>
  public Command Build()
  {
    Command group = new Command(GroupName, CliText.CodeGroup);
    group.Add(BuildGenerate());
    group.Add(BuildRefreshAll());
    group.Add(BuildGrouping());
    return group;
  }

  private Command BuildGenerate()
  {
    Argument<string[]> buildUnitsArgument = new Argument<string[]>(BuildUnitsArgumentName)
    {
      Description = CliText.BuildUnitsArgument,
      Arity = ArgumentArity.OneOrMore,
    };

    CliCommand command = new CliCommand(

      GenerateName,

      CliText.CodeGenerateCommand,

      CliText.BuildUnitListResult,

      ResultFields.BuildUnits,

      CommandFailures.Change);

    command.Add(buildUnitsArgument);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string[] buildUnitTexts = parseResult.GetRequiredValue(buildUnitsArgument);

      return runner.Change(
        call,
        openSystem => openSystem.GenerateCode(BuildUnitsOf(buildUnitTexts)),
        openSystem => Generated(openSystem, BuildUnitsOf(buildUnitTexts)));
    });

    return command;
  }

  private Command BuildRefreshAll()
  {
    CliCommand command = new CliCommand(
      RefreshAllName,
      CliText.CodeRefreshAllCommand,
      CliText.BuildUnitListResult,
      ResultFields.BuildUnits,
      CommandFailures.Change);

    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      return runner.Change(
        call,
        openSystem => openSystem.RefreshAllCode(),
        openSystem => Generated(openSystem, null));
    });

    return command;
  }

  private Command BuildGrouping()
  {
    Argument<CodeGrouping> groupingArgument = new Argument<CodeGrouping>(GroupingArgumentName) { Description = CliText.GroupingArgument };

    CliCommand command = new CliCommand(

      GroupingName,

      CliText.CodeGroupingCommand,

      CliText.CodeGroupingResult,

      ResultFields.CodeGrouping,

      CommandFailures.Change);

    command.Add(groupingArgument);
    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      CodeGrouping grouping = parseResult.GetRequiredValue(groupingArgument);

      return runner.Change(
        call,
        openSystem => openSystem.SetCodeGrouping(grouping),
        openSystem => new CodeGroupingOutput(OutputMapper.NameOf(openSystem.Current.CodeGrouping)));
    });

    return command;
  }

  private static List<BuildUnitRef> BuildUnitsOf(string[] texts) => texts.Select(ScopeText.ParseBuildUnit).ToList();

  // The build units asked for, or every build unit when none were.
  private static BuildUnitsOutput Generated(IOpenSystem openSystem, IReadOnlyList<BuildUnitRef>? asked)
  {
    List<BuildUnitOutput> buildUnits = openSystem.Current.Components
      .SelectMany(component => component.BuildUnits)
      .Where(buildUnit => asked is null || asked.Contains(new BuildUnitRef(buildUnit.ComponentId, buildUnit.Id)))
      .Select(OutputMapper.BuildUnitOf)
      .ToList();

    return new BuildUnitsOutput(buildUnits);
  }
}
