using System.CommandLine;
using System.CommandLine.Help;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// <c>describe</c>: lists every command in the tree, with what its result's fields mean and the
/// failures it can give, and says where the reference docs are.
/// </summary>
public sealed class DescribeCommand
{
  private const string Name = "describe";
  private const string PathSeparator = " ";

  private readonly CliOptions options;
  private readonly SystemFolderRunner runner;
  private readonly string docsFolder;

  /// <summary>
  /// Creates the command's builder.
  /// </summary>
  /// <param name="options">The options every command takes.</param>
  /// <param name="runner">Runs the command and prints its answer.</param>
  /// <param name="docsFolder">The folder beside the app that holds its reference docs.</param>
  public DescribeCommand(CliOptions options, SystemFolderRunner runner, string docsFolder)
  {
    this.options = options;
    this.runner = runner;
    this.docsFolder = docsFolder;
  }

  /// <summary>
  /// Builds <c>describe</c>.
  /// </summary>
  public Command Build()
  {
    CliCommand command = new CliCommand(
      Name,
      CliText.DescribeCommand,
      CliText.DescribeResult,
      ResultFields.Describe,
      CommandFailures.NoFolder);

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
      DocsOutput docs = new DocsOutput(CliText.ManPageCommandLine, docsFolder);
      List<FieldOutput> planFields = ResultFields.PlanFields
        .Select(field => new FieldOutput(field.Name, field.Meaning))
        .ToList();

      object result = new DescribeOutput(commands, docs, planFields);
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
      .Concat(new Option[] { options.System, options.Text, options.Plan, options.NoPlan })
      .Where(option => option is not HelpOption && option is not VersionOption)
      .Distinct()
      .Select(DescribeOption)
      .ToList();

    List<FieldOutput> resultFields = command.ResultFields
      .Select(field => new FieldOutput(field.Name, field.Meaning))
      .ToList();

    List<FailureOutput> failures = command.Failures
      .Select(failure => new FailureOutput(failure.Kind, failure.When))
      .ToList();

    string description = command.Description ?? string.Empty;

    return new CommandOutput(
      path,
      description,
      arguments,
      commandOptions,
      command.Result,
      resultFields,
      failures);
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
