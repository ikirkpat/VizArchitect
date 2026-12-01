using System.CommandLine;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// The <c>code-location</c> commands. This machine's own code location, and the pick between the
/// two, are written right away and take no edit lock; the shared one is part of the system.
/// </summary>
public sealed class CodeLocationCommands
{
  private const string GroupName = "code-location";
  private const string SetName = "set";
  private const string PickName = "pick";
  private const string PathArgumentName = "path";
  private const string SourceArgumentName = "source";

  private readonly CliOptions options;
  private readonly SystemFolderRunner runner;

  /// <summary>
  /// Creates the commands' builder.
  /// </summary>
  public CodeLocationCommands(CliOptions options, SystemFolderRunner runner)
  {
    this.options = options;
    this.runner = runner;
  }

  /// <summary>
  /// Builds the <c>code-location</c> group and its commands.
  /// </summary>
  public Command Build()
  {
    Command group = new Command(GroupName, CliText.CodeLocationGroup);
    group.Add(BuildShow());
    group.Add(BuildSet());
    group.Add(BuildPick());
    return group;
  }

  private Command BuildShow()
  {
    CliCommand command = new CliCommand(
      CommandNames.Show,
      CliText.CodeLocationShowCommand,
      CliText.CodeLocationResult,
      ResultFields.CodeLocation,
      CommandFailures.Read);

    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      return runner.Read(call, OutputMapper.CodeLocationOf);
    });

    return command;
  }

  private Command BuildSet()
  {
    Argument<string> pathArgument = new Argument<string>(PathArgumentName) { Description = CliText.CodeLocationPathArgument };
    Option<bool> machineOption = new Option<bool>("--machine") { Description = CliText.MachineOption };
    Option<bool> sharedOption = new Option<bool>("--shared") { Description = CliText.SharedOption };

    CliCommand command = new CliCommand(

      SetName,

      CliText.CodeLocationSetCommand,

      CliText.CodeLocationResult,

      ResultFields.CodeLocation,

      CommandFailures.Change);

    command.Add(pathArgument);
    command.Add(machineOption);
    command.Add(sharedOption);
    command.Validators.Add(result =>
    {
      bool isMachine = result.GetValue(machineOption);
      bool isShared = result.GetValue(sharedOption);
      if (isMachine == isShared)
      {
        result.AddError(CliText.MachineOrSharedReason);
      }
    });

    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      string pathText = parseResult.GetRequiredValue(pathArgument);
      string path = runner.FullPathOf(pathText);

      if (parseResult.GetValue(machineOption))
      {
        return runner.ChangeThisMachine(
          call,
          openSystem => openSystem.SetMachineCodeLocation(path),
          OutputMapper.CodeLocationOf);
      }

      return runner.Change(
        call,
        openSystem => openSystem.SetSharedCodeLocation(path),
        OutputMapper.CodeLocationOf);
    });

    return command;
  }

  private Command BuildPick()
  {
    Argument<CodeLocationSource> sourceArgument = new Argument<CodeLocationSource>(SourceArgumentName) { Description = CliText.PickArgument };

    CliCommand command = new CliCommand(

      PickName,

      CliText.CodeLocationPickCommand,

      CliText.CodeLocationResult,

      ResultFields.CodeLocation,

      CommandFailures.Read);

    command.Add(sourceArgument);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);
      CodeLocationSource source = parseResult.GetRequiredValue(sourceArgument);

      return runner.ChangeThisMachine(
        call,
        openSystem => openSystem.PickCodeLocationSource(source),
        OutputMapper.CodeLocationOf);
    });

    return command;
  }
}
