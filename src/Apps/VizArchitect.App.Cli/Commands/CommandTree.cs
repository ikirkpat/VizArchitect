using System.CommandLine;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// Every command the app has, under one root command, and how one command line is run: a command
/// line that can't be understood is answered with a <see cref="ErrorKinds.Usage"/> failure.
/// </summary>
public sealed class CommandTree
{
  private const string ParseErrorSeparator = " ";

  private readonly CliOptions options;

  /// <summary>
  /// Builds the command tree.
  /// </summary>
  /// <param name="sessions">Opens and starts systems.</param>
  /// <param name="workingFolder">The folder the app was run in: the system folder when none is named.</param>
  /// <param name="environment">Reads an environment variable, or null when it isn't set.</param>
  /// <param name="docsFolder">The folder beside the app that holds its reference docs and man page.</param>
  public CommandTree(
    ISystemSessions sessions,
    string workingFolder,
    Func<string, string?> environment,
    string docsFolder)
  {
    options = new CliOptions(environment);
    Root = new RootCommand(CliText.AppDescription);
    options.AddTo(Root);

    SystemFolderRunner runner = new SystemFolderRunner(sessions, workingFolder);
    Root.Add(new DescribeCommand(options, runner, docsFolder).Build());
    Root.Add(new SystemCommands(options, runner, sessions).Build());
    Root.Add(new PlanCommands(options, runner, sessions).Build());
    Root.Add(new ComponentCommands(options, runner).Build());
    Root.Add(new BuildUnitCommands(options, runner).Build());
    Root.Add(new ExternalSystemCommands(options, runner).Build());
    Root.Add(new LinkCommands(options, runner).Build());
    Root.Add(new CodeCommands(options, runner).Build());
    Root.Add(new PackageCommands(options, runner).Build());
    Root.Add(new PackageGroupCommands(options, runner).Build());
    Root.Add(new RegionCommands(options, runner).Build());
    Root.Add(new CodeLocationCommands(options, runner).Build());
    Root.Add(new MapCommands(options, runner).Build());
    Root.Add(new FlowCommands(options, runner).Build());
    Root.Add(new FindCommand(options, runner).Build());
    Root.Add(new PatternCommands(options, runner).Build());
    Root.Add(new CommentCommands(options, runner).Build());

    LockCommands lockCommands = new LockCommands(options, runner, sessions);
    Root.Add(lockCommands.BuildLock());
    Root.Add(lockCommands.BuildUnlock());

    ManPage manPage = new ManPage(docsFolder, environment);
    Root.Add(new ManCommand(options, runner, manPage).Build());
  }

  /// <summary>The root of every command.</summary>
  public RootCommand Root { get; }

  /// <summary>
  /// Runs one command line, printing its answer to <paramref name="output"/> and any log, such as
  /// code generation's progress, to <paramref name="log"/>.
  /// </summary>
  /// <returns>The exit code: see <see cref="AnswerWriter"/>.</returns>
  public async Task<int> Run(IReadOnlyList<string> args, TextWriter output, TextWriter log)
  {
    ParseResult parseResult = Root.Parse(args);
    IEnumerable<string> messages = parseResult.Errors.Select(error => error.Message);
    string? misuse = options.MisuseOf(parseResult);
    if (misuse is not null)
    {
      messages = messages.Append(misuse);
    }

    if (messages.Any())
    {
      return FailUsage(parseResult, messages, output);
    }

    InvocationConfiguration configuration = new InvocationConfiguration
    {
      Output = output,
      Error = log,
    };

    return await parseResult.InvokeAsync(configuration);
  }

  private int FailUsage(ParseResult parseResult, IEnumerable<string> messages, TextWriter output)
  {
    bool isText = parseResult.GetValue(options.Text);
    string message = string.Join(ParseErrorSeparator, messages);
    ErrorOutput error = new ErrorOutput(ErrorKinds.Usage, message, null);

    AnswerWriter writer = new AnswerWriter(output);
    return writer.Fail(error, isText);
  }
}
