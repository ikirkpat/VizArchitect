using System.CommandLine;
using System.CommandLine.Help;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// <c>describe</c>: lists every command in the tree, so an agent can learn them without other docs.
/// </summary>
public sealed class DescribeCommand
{
  private const string Name = "describe";
  private const string PathSeparator = " ";

  private readonly CliOptions options;
  private readonly SystemFolderRunner runner;

  /// <summary>
  /// Creates the command's builder.
  /// </summary>
  public DescribeCommand(CliOptions options, SystemFolderRunner runner)
  {
    this.options = options;
    this.runner = runner;
  }

  /// <summary>
  /// Builds <c>describe</c>.
  /// </summary>
  public Command Build()
  {
    CliCommand command = new CliCommand(Name, CliText.DescribeCommand, CliText.DescribeResult);
    command.SetAction(parseResult => Describe(parseResult));
    return command;
  }

  private Task<int> Describe(ParseResult parseResult)
  {
    CommandCall call = options.CallFrom(parseResult);
    Command root = parseResult.RootCommandResult.Command;

    return runner.Run(call, () =>
    {
      List<CommandOutput> commands = new List<CommandOutput>();
      AddCommands(root, string.Empty, commands);
      object result = new DescribeOutput(commands);
      return Task.FromResult(result);
    });
  }

  // Only commands that print a result are listed; groups such as "component" are in their paths.
  private void AddCommands(Command parent, string parentPath, List<CommandOutput> commands)
  {
    foreach (Command command in parent.Subcommands)
    {
      string path = PathOf(parentPath, command);
      if (command is CliCommand cliCommand)
      {
        commands.Add(Describe(cliCommand, path));
      }

      AddCommands(command, path, commands);
    }
  }

  private static string PathOf(string parentPath, Command command)
  {
    if (parentPath.Length == 0)
    {
      return command.Name;
    }

    return parentPath + PathSeparator + command.Name;
  }

  private CommandOutput Describe(CliCommand command, string path)
  {
    List<ParameterOutput> arguments = command.Arguments.Select(DescribeArgument).ToList();

    List<ParameterOutput> commandOptions = command.Options
      .Concat(new Option[] { options.Folder, options.Text })
      .Where(option => option is not HelpOption && option is not VersionOption)
      .Distinct()
      .Select(DescribeOption)
      .ToList();

    string description = command.Description ?? string.Empty;
    return new CommandOutput(path, description, arguments, commandOptions, command.Result);
  }

  private static ParameterOutput DescribeArgument(Argument argument)
  {
    bool isRequired = argument.Arity.MinimumNumberOfValues > 0;
    string description = argument.Description ?? string.Empty;
    return new ParameterOutput(argument.Name, isRequired, description);
  }

  private static ParameterOutput DescribeOption(Option option)
  {
    string description = option.Description ?? string.Empty;
    return new ParameterOutput(option.Name, option.Required, description);
  }
}
