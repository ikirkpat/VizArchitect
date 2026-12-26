using System.CommandLine;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// The <c>map</c> commands.
/// </summary>
public sealed class MapCommands
{
  private const string GroupName = "map";

  private readonly CliOptions options;
  private readonly SystemFolderRunner runner;
  private readonly Option<string> scopeOption = new Option<string>(OptionNames.Scope) { Description = CliText.MapScopeOption, Required = true };
  private readonly Option<string[]> openOption = new Option<string[]>("--open") { Description = CliText.OpenOption };
  private readonly Option<bool> packagesOption = new Option<bool>("--packages") { Description = CliText.PackagesOption };
  private readonly Option<bool> platformLibrariesOption = new Option<bool>("--platform-libraries") { Description = CliText.PlatformLibrariesOption };
  private readonly Option<bool> noOtherBuildUnitsOption = new Option<bool>("--no-other-build-units") { Description = CliText.NoOtherBuildUnitsOption };
  private readonly Option<bool> diffsOnlyOption = new Option<bool>(OptionNames.DiffsOnly) { Description = CliText.DiffsOnlyOption };

  /// <summary>
  /// Creates the commands' builder.
  /// </summary>
  public MapCommands(CliOptions options, SystemFolderRunner runner)
  {
    this.options = options;
    this.runner = runner;
  }

  /// <summary>
  /// Builds the <c>map</c> group and its commands.
  /// </summary>
  public Command Build()
  {
    Command group = new Command(GroupName, CliText.MapGroup);
    group.Add(BuildShow());
    return group;
  }

  private Command BuildShow()
  {
    CliCommand command = new CliCommand(
      CommandNames.Show,
      CliText.MapShowCommand,
      CliText.MapShowResult,
      ResultFields.Map,
      CommandFailures.ReadRefusable);

    command.Add(scopeOption);
    command.Add(openOption);
    command.Add(packagesOption);
    command.Add(platformLibrariesOption);
    command.Add(noOtherBuildUnitsOption);
    command.Add(diffsOnlyOption);
    command.Add(options.Grouping);
    command.SetAction(parseResult => Show(parseResult));
    return command;
  }

  private Task<int> Show(ParseResult parseResult)
  {
    CommandCall call = options.CallFrom(parseResult);
    string scopeText = parseResult.GetRequiredValue(scopeOption);
    string[] openTexts = parseResult.GetValue(openOption) ?? Array.Empty<string>();
    bool showsPackages = parseResult.GetValue(packagesOption);
    bool showsPlatformLibraries = parseResult.GetValue(platformLibrariesOption);
    bool hidesOtherBuildUnits = parseResult.GetValue(noOtherBuildUnitsOption);
    bool isDiffsOnly = parseResult.GetValue(diffsOnlyOption);

    return runner.Read(call, openSystem =>
    {
      CodeScopeRef scope = ScopeText.ParseScope(scopeText);
      List<CodeBoxRef> expanded = openTexts.Select(ScopeText.ParseBox).ToList();
      bool showsOtherBuildUnits = !hidesOtherBuildUnits;
      CodeGrouping grouping = options.GroupingOf(parseResult, openSystem);

      CodeMapRequest request = new CodeMapRequest(
        scope,
        expanded,
        showsPlatformLibraries,
        showsPackages,
        showsOtherBuildUnits,
        null,
        isDiffsOnly,
        grouping,
        ShowsRegions: true);

      CodeMapDto map = openSystem.CodeMapFor(request);
      return OutputMapper.CodeMapOf(scope, map, isDiffsOnly);
    });
  }
}
