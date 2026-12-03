using System.CommandLine;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// The <c>flow</c> commands: a member's method flow.
/// </summary>
public sealed class FlowCommands
{
  private const string GroupName = "flow";

  private readonly CliOptions options;
  private readonly SystemFolderRunner runner;
  private readonly Argument<string> memberArgument = new Argument<string>("member") { Description = CliText.FlowMemberArgument };
  private readonly Option<bool> platformLibrariesOption = new Option<bool>("--platform-libraries") { Description = CliText.PlatformLibrariesOption };

  /// <summary>
  /// Creates the commands' builder.
  /// </summary>
  public FlowCommands(CliOptions options, SystemFolderRunner runner)
  {
    this.options = options;
    this.runner = runner;
  }

  /// <summary>
  /// Builds the <c>flow</c> group and its commands.
  /// </summary>
  public Command Build()
  {
    Command group = new Command(GroupName, CliText.FlowGroup);
    group.Add(BuildShow());
    return group;
  }

  private Command BuildShow()
  {
    CliCommand command = new CliCommand(
      CommandNames.Show,
      CliText.FlowShowCommand,
      CliText.FlowShowResult,
      ResultFields.Flow,
      CommandFailures.ReadRefusable);

    command.Add(memberArgument);
    command.Add(platformLibrariesOption);
    command.SetAction(parseResult => Show(parseResult));
    return command;
  }

  private Task<int> Show(ParseResult parseResult)
  {
    CommandCall call = options.CallFrom(parseResult);
    string memberText = parseResult.GetRequiredValue(memberArgument);
    bool showsPlatformLibraries = parseResult.GetValue(platformLibrariesOption);

    return runner.Read(call, openSystem =>
    {
      CodeBoxRef member = ScopeText.ParseBox(memberText);
      MethodFlowRequest request = new MethodFlowRequest(member, Array.Empty<string>(), showsPlatformLibraries);
      MethodFlowDto flow = openSystem.MethodFlowFor(request);
      return OutputMapper.FlowOf(member, flow);
    });
  }
}
