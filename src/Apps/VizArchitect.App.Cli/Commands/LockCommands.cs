using System.CommandLine;
using VizArchitect.App.Cli.Output;
using VizArchitect.App.Cli.Running;
using VizArchitect.App.Cli.Text;
using VizArchitect.Core.Api;

namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// <c>lock</c> and <c>unlock</c>: start and end an agent's session, which holds the system's edit
/// lock so the desktop stays read-only while the agent works.
/// </summary>
public sealed class LockCommands
{
  private const string LockName = "lock";
  private const string UnlockName = "unlock";

  private readonly CliOptions options;
  private readonly SystemFolderRunner runner;
  private readonly ISystemSessions sessions;

  /// <summary>
  /// Creates the commands' builder.
  /// </summary>
  public LockCommands(CliOptions options, SystemFolderRunner runner, ISystemSessions sessions)
  {
    this.options = options;
    this.runner = runner;
    this.sessions = sessions;
  }

  /// <summary>
  /// Builds <c>lock</c>.
  /// </summary>
  public Command BuildLock()
  {
    CliCommand command = new CliCommand(
      LockName,
      CliText.LockCommand,
      CliText.LockResult,
      ResultFields.Session,
      CommandFailures.Lock);

    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);

      return runner.Run(call, async () =>
      {
        string systemFilePath = runner.SystemFilePathOf(call);
        string token = await sessions.StartEditSession(systemFilePath);
        return new SessionOutput(token, DateTimeOffset.Now);
      });
    });

    return command;
  }

  /// <summary>
  /// Builds <c>unlock</c>.
  /// </summary>
  public Command BuildUnlock()
  {
    CliCommand command = new CliCommand(
      UnlockName,
      CliText.UnlockCommand,
      CliText.EmptyResult,
      ResultFields.Empty,
      CommandFailures.Read);

    command.Add(options.Session);
    command.SetAction(parseResult =>
    {
      CommandCall call = options.CallFrom(parseResult);

      return runner.Run(call, () =>
      {
        if (call.SessionId is null)
        {
          throw new FormatException(CliText.NoSessionToEndReason);
        }

        string systemFilePath = runner.SystemFilePathOf(call);
        sessions.EndEditSession(systemFilePath, call.SessionId);
        object result = new EmptyOutput();
        return Task.FromResult(result);
      });
    });

    return command;
  }
}
